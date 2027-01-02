// Use named property reads: the production minifier renames defaulted shorthand keys.
function LoadGridData(options) {
	const tableId = options.tableId;
	const $table = $(tableId);
	if (!$table.length) return;

	const existing = $table.data("listingGrid");
	const canRefresh = existing ? existing.matches(options) : false;
	if (canRefresh) {
		existing.refresh(options.extraParams);
		return;
	}
	if ($.fn.DataTable.isDataTable(tableId)) {
		$table.DataTable().destroy();
	}

	initializeListingGrid(options, tableId, $table);
}

// Keep callback state outside the early-return guards so NUglify preserves its scope.
// The bundle also disables local renaming to preserve the request callbacks' captures.
function initializeListingGrid(options, tableId, $table) {
	const $host = options.loadingHostSelector ? $(options.loadingHostSelector) : $table.closest(".dt-listing-host");
	const $overlay = $host.children(".dt-listing-overlay");
	const $search = $(options.searchSelector);
	const initialOrder = Array.isArray(options.order) ? options.order : [[0, "asc"]];
	const grid = {
		matches: function (next) {
			return options.columns === next.columns && options.url === next.url &&
				options.permissionGrid === next.permissionGrid && options.scrollX === next.scrollX &&
				options.scrollY === next.scrollY && options.loadingHostSelector === next.loadingHostSelector &&
				options.searchSelector === next.searchSelector && JSON.stringify(options.order) === JSON.stringify(next.order);
		},
		refresh: refresh,
		cancel: function () { interrupt("cancelled"); }
	};
	let extraParams = options.extraParams;
	let active = null;
	let timer = null;
	let resume = false;
	let resumeSearch = false;
	let composing = false;
	let $retry = $();
	$table.data("listingGrid", grid);
	$host.toggleClass("has-listing-overlay", !!$overlay.length);

	function loading(busy) {
		$host.toggleClass("is-loading", busy).attr("aria-busy", String(busy));
		$overlay.attr("aria-busy", String(busy)).attr("aria-hidden", String(!busy));
		$table.toggleClass("table-blur", busy && !$overlay.length).attr("aria-busy", String(busy));
		const $wrapper = $table.closest(".dataTables_wrapper");
		$wrapper.attr("inert", busy ? "" : null);
		if (!busy) $wrapper.find(".dataTables_processing").hide();
	}

	function begin() {
		interrupt("superseded");
		$retry.remove();
		const operation = {};
		active = operation;
		grid.completion = new Promise(function (resolve) { operation.resolve = resolve; });
		loading(true);
		return operation;
	}

	function finish(operation, status) {
		if (active !== operation) return;
		active = null;
		if (status !== "superseded") loading(false);
		operation.resolve(status);
	}

	function interrupt(status) {
		clearTimeout(timer);
		timer = null;
		const previous = active;
		if (previous) {
			// Relinquish ownership before abort, which can synchronously invoke fail().
			finish(previous, status);
			if (previous.xhr) previous.xhr.abort();
		} else if (status !== "superseded") {
			loading(false);
		}
	}

	function refresh(params) {
		extraParams = params;
		// Match the old list reset without tearing down a structurally identical table.
		$table.DataTable().order($.extend(true, [], initialOrder)).page.len(10).draw();
	}

	function scheduleSearch() {
		const pending = begin();
		timer = setTimeout(function () {
			timer = null;
			if (active !== pending) return;
			// Reuse this operation only for the draw dispatched by this search.
			pending.dispatching = true;
			try {
				refresh(extraParams);
			} finally {
				if (pending.dispatching) finish(pending, "cancelled");
			}
		}, 350);
	}

	function suspend() {
		resumeSearch = !!timer || composing;
		resume = !!active || resumeSearch;
		composing = false;
		if (resume) interrupt("cancelled");
	}

	function restore() {
		if (!resume) return;
		resume = false;
		if (resumeSearch) return refresh(extraParams);
		$table.DataTable().ajax.reload(null, false);
	}

	$search.on("compositionstart.dtblListing", function () {
		composing = true;
		interrupt("cancelled");
	}).on("compositionend.dtblListing", function () {
		composing = false;
		scheduleSearch();
	}).on("input.dtblListing", function () {
		if (!composing) scheduleSearch();
	});

	$(window).on("pagehide.dtblListing", suspend).on("pageshow.dtblListing", restore);
	$table.on("preXhr.dt.dtblListing", function () {
		loading(true);
	}).on("destroy.dt.dtblListing", function () {
		interrupt("cancelled");
		$retry.remove();
		$host.removeClass("has-listing-overlay");
		$search.off(".dtblListing");
		$table.off(".dtblListing").removeData("listingGrid");
		$(window).off("pagehide.dtblListing", suspend).off("pageshow.dtblListing", restore);
	});

	function fail(operation, xhr) {
		if (operation !== active) return;
		finish(operation, "failed");
		$table.show();
		const $wrapper = $table.closest(".dataTables_wrapper");
		$wrapper.find(".dataTables_empty").empty();
		$retry = $('<button type="button" class="btn btn-light-primary btn-sm">Unable to load data. Retry</button>')
			.insertBefore($wrapper).on("click", function () { $table.DataTable().ajax.reload(null, false); });
		if (options.permissionGrid && window.InsGridPermissions) {
			window.InsGridPermissions.handleFailure(tableId, xhr, {
				loadingHostSelector: options.loadingHostSelector,
				clearRowsOnForbidden: true,
				viewLost: true
			});
		} else {
			toastr.error("Failed to load data. Please try again later.");
		}
	}

	function request(source, data, callback, settings) {
		const dispatchingSearch = active ? active.dispatching : false;
		const operation = dispatchingSearch ? active : begin();
		operation.dispatching = false;
		try {
			ConfigureServerSideSorting(settings, settings.aoColumns, data);
			if (Array.isArray(extraParams)) {
				extraParams.forEach(function (param) {
					data.push(param.name === "searchText" && $search.length
						? { name: param.name, value: $search.val() } : param);
				});
			}
			operation.xhr = settings.jqXHR = $.ajax({
				dataType: "json",
				type: "POST",
				url: source,
				data: data,
				async: true
			});
			operation.xhr.done(function (json, status, xhr) {
				if (operation !== active) return;
				if (!json || !Array.isArray(json.data) || !Number.isInteger(json.iTotalRecords) ||
					!Number.isInteger(json.iTotalDisplayRecords) || json.iTotalRecords < 0 ||
					json.iTotalDisplayRecords < 0 || json.error || json.sError ||
					(options.permissionGrid && !window.InsGridPermissions)) {
					fail(operation, xhr);
					return;
				}
				try {
					// DataTables 1.10 draws and runs initComplete synchronously in this callback.
					// Only this operation's draw counts, never a later unrelated draw.
					let drawn = false;
					function markDraw(event, owner) { drawn = owner === settings; }
					$table.on("draw.dt.dtblListing", markDraw);
					try {
						callback(json);
					} finally {
						$table.off("draw.dt.dtblListing", markDraw);
					}
					if (drawn) finish(operation, "success");
					else fail(operation, xhr);
				} catch (error) {
					console.error("DataTable rendering failed", error);
					fail(operation, xhr);
				}
			}).fail(function (xhr, status) {
				if (status === "abort" || status === "canceled") finish(operation, "cancelled");
				else fail(operation, xhr);
			});
		} catch (error) {
			console.error("DataTable request failed", error);
			fail(operation, { status: 0 });
		}
	}

	loading(true);
	$table.dataTable({
		processing: true,
		serverSide: true,
		filter: false,
		scrollY: options.scrollY === undefined ? "50vh" : options.scrollY,
		scrollX: options.scrollX !== false,
		scrollCollapse: false,
		autoWidth: false,
		sPaginationType: "full_numbers",
		sAjaxSource: options.url,
		aaSorting: $.extend(true, [], initialOrder),
		dom: '<"top"iflp>rt<"bottom"iflp>',
		lengthMenu: [10, 30, 50, 100],
		language: {
			emptyTable: "No data available",
			info: "Showing _START_ - _END_ of _TOTAL_ ",
			infoEmpty: "Showing 0 - _END_ of _TOTAL_",
			infoFiltered: "(filtered from _MAX_ total entries)",
			lengthMenu: " _MENU_ ",
			sProcessing: '<div class="spinner spinner-primary spinner-lg mr-15"></div>'
		},
		aoColumns: options.columns,
		fnServerData: request,
		initComplete: function () {
			$table.show();
			this.api().columns.adjust();
		},
		drawCallback: function () {
			// Page size stays disabled while this table has nothing to page, matching the disabled paging buttons.
			let api = this.api();
			let $length = $(api.table().container()).find('.dataTables_length select');
			if (api.page.info().recordsDisplay === 0) {
				$length.prop('disabled', true).attr('aria-disabled', 'true').addClass('dt-length-disabled');
			} else {
				$length.prop('disabled', false).removeAttr('aria-disabled').removeClass('dt-length-disabled');
			}
		}
	});
}

// Additive API: LoadGridData still returns undefined and DataTable() remains synchronous.
LoadGridData.whenSettled = function (tableId) {
	const grid = $(tableId).data("listingGrid");
	const completion = grid ? grid.completion : null;
	return completion || Promise.resolve("cancelled");
};

function ConfigureServerSideSorting(oSettings, objCols, aoData) {
	if (oSettings.aaSorting.length !== 0) {
		const arrCols = objCols.map(col => col.mData);

		const sColumnsItem = aoData.find(item => item.name === "sColumns");
		if (sColumnsItem) {
			sColumnsItem.value = arrCols.join("|");
		}

		const sortIndex = oSettings.aaSorting[0][0];
		aoData.push({
			name: "SortingField",
			value: arrCols[sortIndex]
		});
	} else {
		aoData.push({
			name: "SortingField",
			value: "0"
		});
	}
}
