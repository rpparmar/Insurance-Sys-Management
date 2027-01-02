(function ($) {
    "use strict";

    var grid = "#dt_customers";
    var columnsConfig;
    var actionPending = false;

    function getCapabilities() {
        var base = InsGridPermissions.readCapabilities(grid);
        var table = document.querySelector(grid);
        var valid = base.optedIn === true && base.setupValid === true && !!table;
        return {
            canEdit: valid && base.canEdit === true,
            canDelete: valid && base.canDelete === true,
            canContact: valid && table.getAttribute("data-customer-can-contact") === "true",
            canAssign: valid && table.getAttribute("data-customer-can-assign") === "true",
            canStatus: valid && table.getAttribute("data-customer-can-status") === "true",
            canPolicies: valid && table.getAttribute("data-customer-can-policies") === "true"
        };
    }

    function encodeCustomerAttr(value) {
        return InsGridPermissions.encodeText(value);
    }

    function isCustomerActive(value) {
        return value === true || value === 1 || value === "1" || value === "True" || value === "true";
    }

    function isCustomerInactive(value) {
        return value === false || value === 0 || value === "0" || value === "False" || value === "false";
    }

    function customerStatusBadge(value) {
        if (isCustomerActive(value))
            return '<span class="label font-weight-bold label-lg label-light-primary label-inline">Active</span>';
        if (isCustomerInactive(value))
            return '<span class="label font-weight-bold label-lg label-light-danger label-inline">Inactive</span>';
        return '<span class="text-muted">NA</span>';
    }

    function customerStatusAction(value, encryptedId) {
        if (!encryptedId || (!isCustomerActive(value) && !isCustomerInactive(value)))
            return "";

        var active = isCustomerActive(value);
        var title = active ? "Mark inactive" : "Mark active";
        var icon = active ? "fas fa-user-slash" : "fas fa-user-check";
        var tone = active ? "btn-text-warning" : "btn-text-success";
        return '<a href="javascript:;" class="btn btn-sm btn-icon btn-lg-light ' + tone + ' mr-2 js-customer-status" ' +
            'data-id="' + encodeCustomerAttr(encryptedId) + '" data-active="' + (active ? "1" : "0") + '" title="' + title + '">' +
            '<i class="' + icon + '"></i></a>';
    }

    function actionButton(cls, encryptedId, title, icon) {
        return '<button type="button" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-2 ' + cls + '" ' +
            'data-id="' + encodeCustomerAttr(encryptedId) + '" title="' + encodeCustomerAttr(title) + '" aria-label="' + encodeCustomerAttr(title) + '">' +
            '<i class="' + icon + '"></i></button>';
    }

    function buildColumns() {
        var caps = getCapabilities();
        var text = $.fn.dataTable.render.text();
        var showActions = caps.canEdit || caps.canDelete || caps.canAssign || caps.canStatus || caps.canContact;

        var cols = [
            { data: "FirstName", bSortable: true, render: text },
            { data: "LastName", bSortable: true, render: text }
        ];

        if (caps.canContact) {
            cols.push({ data: "Email", bSortable: true, render: text });
            cols.push({ data: "Phone", bSortable: false, render: text });
        }

        cols.push({
            data: "DOB",
            bSortable: true,
            render: function (data) {
                if (!data || data === "NA" || !moment(data).isValid()) {
                    return "NA";
                }
                return moment(data).format("YYYY/MM/DD");
            }
        });

        if (caps.canPolicies) {
            cols.push({
                data: "PolicyCount",
                title: "No Of Policies",
                bSortable: true,
                className: "text-right",
                defaultContent: "0",
                render: function (data, type, full) {
                    var count = data != null && data !== "" ? parseInt(data, 10) : 0;
                    if (isNaN(count)) count = 0;
                    var cid = full.EncryptedCustomerId;
                    if (!cid) {
                        return '<span class="text-muted">' + count + "</span>";
                    }
                    var href = globalvar.policiesUrl + encodeURIComponent(cid);
                    if (!InsGridPermissions.isSafeRelativeUrl(href.split("?")[0])) {
                        return '<span class="text-muted">' + count + "</span>";
                    }
                    return '<a href="' + encodeCustomerAttr(href) + '" class="font-weight-bold text-primary">' + count + "</a>";
                }
            });
        }

        cols.push({
            data: "IsActive",
            title: "Status",
            bSortable: true,
            defaultContent: "",
            className: "text-center",
            render: function (data) {
                return customerStatusBadge(data);
            }
        });

        if (showActions) {
            cols.push({
                title: "Actions",
                bSortable: false,
                width: "240px",
                defaultContent: "",
                className: "text-center",
                render: function (data, type, full) {
                    var editRef = full.EncryptedCustomerId || "";
                    if (!editRef) {
                        return "";
                    }

                    var html = "";
                    if (caps.canContact) {
                        html += actionButton("js-customer-contact", editRef, "Contact details", "fas fa-address-card");
                    }
                    if (caps.canStatus) {
                        html += customerStatusAction(full.IsActive, editRef);
                    }
                    if (caps.canAssign) {
                        html += actionButton("js-customer-assign", editRef, "Assign customer", "fas fa-user-tag");
                    }
                    html += InsGridPermissions.renderActions(grid, full, {
                        edit: function () {
                            return InsGridPermissions.buildEditLink(globalvar.editUrl + encodeURIComponent(editRef), "Edit customer");
                        },
                        delete: function () {
                            return actionButton("js-customer-delete btn-text-danger btn-hover-light-danger", editRef, "Delete customer", "flaticon-delete");
                        }
                    });
                    return html;
                }
            });
        }

        return cols;
    }

    function initDataTable() {
        if (!columnsConfig) {
            columnsConfig = buildColumns();
        }
        LoadGridData({
            searchSelector: "#txtSearch",
            tableId: grid,
            url: globalvar.listingURL,
            columns: columnsConfig,
            permissionGrid: true,
            extraParams: [
                { name: "searchText", value: $("#txtSearch").val() },
                { name: "statusFilter", value: $("#ddlCustomerStatus").val() || "" }
            ],
            loadingHostSelector: "#dvCustomerListing"
        });
    }

    function showRequestFailure(xhr) {
        if (xhr.status === 404 || xhr.status === 409) {
            toastr.warning("The customer changed or is no longer available. The list will refresh.");
            initDataTable();
        } else if (xhr.status === 400) {
            toastr.error("The request was rejected. Reload the page and try again.");
        } else {
            InsGridPermissions.handleFailure(grid, xhr, {
                loadingHostSelector: "#dvCustomerListing",
                clearRowsOnForbidden: xhr.status === 403
            });
        }
    }

    function viewContactDetails(encryptedId) {
        return $.ajax({
            url: globalvar.contactDetailsUrl,
            type: "GET",
            data: { id: encryptedId },
            dataType: "json"
        }).fail(showRequestFailure).then(function (d) {
            function rowHtml(label, value) {
                var safeVal = value ? encodeCustomerAttr(value) : "NA";
                return '<div class="d-flex justify-content-between py-1 border-bottom">' +
                    '<span class="font-weight-bold text-muted mr-3">' + encodeCustomerAttr(label) + "</span>" +
                    '<span class="text-right">' + safeVal + "</span></div>";
            }

            var html = '<div class="text-left">' +
                rowHtml("Phone", d.phone) +
                rowHtml("Email", d.email) +
                rowHtml("Address Line 1", d.addressLine1) +
                rowHtml("Address Line 2", d.addressLine2) +
                rowHtml("City", d.city) +
                rowHtml("Zipcode", d.zipCode) +
                rowHtml("Country", d.countryName) +
                rowHtml("State", d.stateName) +
                "</div>";

            return Swal.fire({
                title: "Contact Details",
                html: html,
                confirmButtonText: "Close"
            });
        });
    }

    function assignCustomer(encryptedId) {
        return $.ajax({
            url: globalvar.assignmentOptionsUrl,
            type: "GET",
            data: { id: encryptedId },
            dataType: "json"
        }).fail(showRequestFailure).then(function (response) {
            var select = document.createElement("select");
            select.className = "form-control";
            select.setAttribute("aria-label", "Assigned To");
            select.add(new Option("Select an employee", ""));
            (response.options || []).forEach(function (option) {
                select.add(new Option(option.text, option.value, false, option.selected === true));
            });
            if (!response.options || !response.options.length) {
                toastr.info("There are no eligible employees to assign.");
                return;
            }
            return Swal.fire({
                title: "Assign customer",
                html: select,
                showCancelButton: true,
                confirmButtonText: "Assign",
                preConfirm: function () {
                    if (!select.value) {
                        Swal.showValidationMessage("Select an employee.");
                        return false;
                    }
                    return select.value;
                }
            }).then(function (result) {
                if (!result.value) return;
                var token = $('input[name="__RequestVerificationToken"]').val();
                return $.ajax({
                    type: "POST",
                    url: globalvar.assignUrl,
                    data: {
                        id: encryptedId,
                        assignedTo: result.value,
                        assignmentTicket: response.assignmentTicket
                    },
                    dataType: "json",
                    headers: { RequestVerificationToken: token }
                }).fail(showRequestFailure).then(function (saved) {
                    if (saved && saved.changed === true) {
                        toastr.success("Customer assigned.");
                        initDataTable();
                    } else if (saved && saved.changed === false) {
                        toastr.info("The customer assignment is unchanged.");
                    }
                });
            });
        });
    }

    $(function () {
        if (!globalvar.IsformView) {
            initDataTable();
        }
        if (parseInt(globalvar.rowsaffected, 10) > 0)
            toastr.success(globalvar.tostarMsg);
        else if (parseInt(globalvar.rowsaffected, 10) === 0)
            toastr.error(globalvar.tostarMsg);

        $("#ddlCustomerStatus").on("change", function () {
            initDataTable();
        });

        $(document).on("click", ".js-customer-contact", function (event) {
            event.preventDefault();
            var caps = getCapabilities();
            var encryptedId = $(this).attr("data-id");
            if (!caps.canContact || !encryptedId || actionPending) return;
            actionPending = true;
            Promise.resolve(viewContactDetails(encryptedId)).always(function () { actionPending = false; });
        });

        $(document).on("click", ".js-customer-assign", function (event) {
            event.preventDefault();
            var caps = getCapabilities();
            var encryptedId = $(this).attr("data-id");
            if (!caps.canAssign || !encryptedId || actionPending) return;
            actionPending = true;
            Promise.resolve(assignCustomer(encryptedId)).always(function () { actionPending = false; });
        });

        $(document).on("click", ".js-customer-delete", function (event) {
            event.preventDefault();
            var caps = getCapabilities();
            var encryptedId = $(this).attr("data-id");
            if (!caps.canDelete || !encryptedId || actionPending) return;
            actionPending = true;
            Promise.resolve(InsGridPermissions.deleteRow({
                tableSelector: grid,
                id: encryptedId,
                controllerName: "Customer",
                recordLabel: "Customer",
                recheckViewOnForbidden: true
            })).then(function (deleted) {
                actionPending = deleted === true;
            }, function () {
                actionPending = false;
            });
        });

        $(document).on("click", ".js-customer-status", function (event) {
            event.preventDefault();
            var caps = getCapabilities();
            var $button = $(this);
            var encryptedId = $button.attr("data-id");
            if (!caps.canStatus || !encryptedId || actionPending) return;

            var currentlyActive = $button.attr("data-active") === "1";
            var nextActive = !currentlyActive;
            var title = nextActive ? globalconst.activateRecord : globalconst.deactivateRecord;

            Swal.fire({
                title: title,
                text: "",
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "Yes",
                cancelButtonText: globalconst.cancelBtnTitle
            }).then(function (result) {
                if (!result.value) return;
                actionPending = true;
                var token = $('input[name="__RequestVerificationToken"]').val();
                $.ajax({
                    type: "POST",
                    url: globalvar.updateStatusUrl,
                    data: { id: encryptedId, status: nextActive },
                    headers: { RequestVerificationToken: token },
                    success: function (response) {
                        if (response && response.success) {
                            toastr.success(globalconst.statusChangeMsg);
                            initDataTable();
                            return;
                        }
                        toastr.error((response && response.message) ? response.message : "Unable to change customer status.");
                    },
                    error: function (xhr) {
                        showRequestFailure(xhr);
                    },
                    complete: function () {
                        actionPending = false;
                    }
                });
            });
        });
    });
})(jQuery);
