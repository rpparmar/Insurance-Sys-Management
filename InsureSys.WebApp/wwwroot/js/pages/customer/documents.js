/**
 * Customer and policy documents: repeater upload, list, view, download, and delete.
 */
(function ($) {
    'use strict';

    function token() {
        return $('input[name="__RequestVerificationToken"]').first().val() || '';
    }

    function formatSize(bytes) {
        var size = Number(bytes) || 0;
        if (size < 1024) return size + ' B';
        if (size < 1048576) return (size / 1024).toFixed(1) + ' KB';
        return (size / 1048576).toFixed(1) + ' MB';
    }

    function formatDate(value) {
        if (!value || typeof moment === 'undefined' || !moment(value).isValid()) return '';
        return moment(value).format('MM/DD/YYYY hh:mm A');
    }

    function extensionOf(name) {
        var parts = String(name || '').toLowerCase().split('.');
        return parts.length > 1 ? parts.pop() : '';
    }

    function showSpinner($section, visible) {
        $section.find('.documents-spinner').toggleClass('d-none', !visible);
    }

    function rowTemplate($section) {
        var template = $section.find('.documents-row-template').get(0);
        return template ? $(template.content.firstElementChild.cloneNode(true)) : $();
    }

    function addRow($section) {
        var maxRows = parseInt($section.attr('data-max-files-per-request'), 10) || 1;
        var $repeater = $section.find('.documents-repeater');
        if ($repeater.children('.documents-repeater-row').length >= maxRows) {
            if (typeof toastr !== 'undefined') toastr.warning('You can add up to ' + maxRows + ' file(s) in one upload.');
            return;
        }
        var $row = rowTemplate($section);
        var inputId = 'documents-file-' + Date.now() + '-' + Math.floor(Math.random() * 100000);
        $row.find('.documents-file').attr('id', inputId);
        $row.find('.custom-file-label').attr('for', inputId);
        $repeater.append($row);
    }

    function validateRow($section, $row) {
        var ok = true;
        var maxBytes = parseInt($section.attr('data-max-bytes'), 10) || 0;
        var allowed = String($section.attr('data-allowed-extensions') || '').toLowerCase().split(',').filter(Boolean);
        var maxName = parseInt($section.attr('data-max-display-name'), 10) || 150;
        var type = ($row.find('.documents-type').val() || '').toString();
        var name = ($row.find('.documents-display-name').val() || '').toString();
        var fileInput = $row.find('.documents-file').get(0);
        var file = fileInput && fileInput.files ? fileInput.files[0] : null;

        $row.find('.is-invalid').removeClass('is-invalid');
        $row.find('.invalid-feedback').text('').hide();

        if (!type) {
            $row.find('.documents-type').addClass('is-invalid');
            $row.find('.documents-type-error').text('Select a document type.').show();
            ok = false;
        }
        if (name.length > maxName) {
            $row.find('.documents-display-name').addClass('is-invalid');
            $row.find('.documents-name-error').text('The display name is too long.').show();
            ok = false;
        }
        if (!file) {
            $row.find('.documents-file').addClass('is-invalid');
            $row.find('.documents-file-error').text('Choose a file.').show();
            ok = false;
        } else {
            var ext = extensionOf(file.name);
            if (allowed.indexOf(ext) < 0) {
                $row.find('.documents-file').addClass('is-invalid');
                $row.find('.documents-file-error').text('This file type is not allowed.').show();
                ok = false;
            } else if (file.size > maxBytes) {
                $row.find('.documents-file').addClass('is-invalid');
                $row.find('.documents-file-error').text('This file is larger than the allowed size.').show();
                ok = false;
            }
        }
        return ok;
    }

    function renderList($section, documents) {
        var $body = $section.find('.documents-list-body');
        $body.empty();
        if (!documents || !documents.length) {
            $body.append('<tr class="documents-empty-row"><td colspan="7" class="text-muted text-center">No documents attached.</td></tr>');
            return;
        }

        documents.forEach(function (doc) {
            var tokenValue = doc.documentToken || doc.DocumentToken || '';
            var viewUrl = '/Documents/Download?token=' + encodeURIComponent(tokenValue) + '&inline=true';
            var downloadUrl = '/Documents/Download?token=' + encodeURIComponent(tokenValue) + '&inline=false';
            var typeLabel = doc.documentTypeLabel || doc.DocumentTypeLabel || doc.documentTypeCode || '';
            var row = '<tr>' +
                '<td>' + $('<div>').text(doc.displayName || doc.DisplayName || '').html() + '</td>' +
                '<td><span class="label label-inline label-light-primary font-weight-bold">' + $('<div>').text(typeLabel).html() + '</span></td>' +
                '<td>' + $('<div>').text(doc.originalFileName || doc.OriginalFileName || '').html() + '</td>' +
                '<td>' + formatSize(doc.sizeBytes || doc.SizeBytes) + '</td>' +
                '<td>' + formatDate(doc.uploadedOn || doc.UploadedOn) + '</td>' +
                '<td>' + $('<div>').text(doc.uploadedByName || doc.UploadedByName || '').html() + '</td>' +
                '<td class="text-right text-nowrap">' +
                '<a class="btn btn-sm btn-icon btn-light-primary mr-1" target="_blank" rel="noopener" href="' + viewUrl + '" title="View" aria-label="View"><i class="fas fa-eye"></i></a>' +
                '<a class="btn btn-sm btn-icon btn-light-info mr-1 documents-download" href="' + downloadUrl + '" data-file-name="' + encodeURIComponent(doc.originalFileName || doc.OriginalFileName || 'document') + '" title="Download" aria-label="Download"><i class="fas fa-download"></i></a>' +
                '<button type="button" class="btn btn-sm btn-icon btn-light-danger documents-delete" data-token="' + tokenValue + '" title="Delete" aria-label="Delete"><i class="fas fa-trash"></i></button>' +
                '</td></tr>';
            $body.append(row);
        });
    }

    function loadList($section) {
        if ($section.attr('data-can-attach') !== 'true') return;
        showSpinner($section, true);
        $.getJSON('/Documents/List', {
            customerToken: $section.attr('data-customer-token'),
            policyToken: $section.attr('data-policy-token') || ''
        }).done(function (response) {
            renderList($section, (response && (response.documents || response.Documents)) || []);
        }).fail(function (xhr) {
            if (xhr.status === 403 && typeof toastr !== 'undefined') toastr.error('You cannot open these documents.');
        }).always(function () {
            showSpinner($section, false);
        });
    }

    function upload($section) {
        var $rows = $section.find('.documents-repeater-row');
        if (!$rows.length) {
            if (typeof toastr !== 'undefined') toastr.warning('Add at least one document.');
            return;
        }

        var valid = true;
        $rows.each(function () {
            if (!validateRow($section, $(this))) valid = false;
        });
        if (!valid) return;

        var form = new FormData();
        form.append('__RequestVerificationToken', token());
        form.append('customerToken', $section.attr('data-customer-token') || '');
        form.append('policyToken', $section.attr('data-policy-token') || '');
        $rows.each(function (index) {
            var $row = $(this);
            var file = $row.find('.documents-file').get(0).files[0];
            form.append('files', file);
            form.append('documentTypeCode[' + index + ']', $row.find('.documents-type').val() || '');
            form.append('displayName[' + index + ']', $row.find('.documents-display-name').val() || '');
        });

        var $progress = $section.find('.documents-upload-progress');
        var $bar = $progress.find('.progress-bar');
        $progress.removeClass('d-none');
        $bar.css('width', '0%');
        showSpinner($section, true);

        $.ajax({
            url: '/Documents/Upload',
            type: 'POST',
            data: form,
            processData: false,
            contentType: false,
            xhr: function () {
                var xhr = $.ajaxSettings.xhr();
                if (xhr.upload) {
                    xhr.upload.addEventListener('progress', function (event) {
                        if (event.lengthComputable) {
                            $bar.css('width', Math.round((event.loaded / event.total) * 100) + '%');
                        }
                    });
                }
                return xhr;
            }
        }).done(function (response) {
            var files = (response && (response.files || response.Files)) || [];
            var $results = $section.find('.documents-row-results').empty();
            var remaining = [];
            $rows.each(function (index) {
                var item = files[index] || {};
                var success = item.success === true || item.Success === true;
                var message = item.message || item.Message || '';
                var name = item.originalFileName || item.OriginalFileName || '';
                $results.append('<div class="' + (success ? 'text-success' : 'text-danger') + '">' +
                    $('<div>').text(name + ': ' + message).html() + '</div>');
                if (!success) remaining.push(this);
            });
            $section.find('.documents-repeater').empty();
            remaining.forEach(function () {
                addRow($section);
            });
            if (response && (response.success === false || response.Success === false) && (response.message || response.Message)) {
                if (typeof toastr !== 'undefined') toastr.error(response.message || response.Message);
            }
            loadList($section);
        }).fail(function (xhr) {
            var message = xhr.status === 400 ? 'The upload was rejected.' : 'The upload failed.';
            if (xhr.status === 403) message = 'You cannot upload these documents.';
            if (typeof toastr !== 'undefined') toastr.error(message);
        }).always(function () {
            showSpinner($section, false);
            $progress.addClass('d-none');
        });
    }

    function downloadDocument($section, url, fileName) {
        showSpinner($section, true);
        fetch(url, { credentials: 'same-origin' })
            .then(function (response) {
                if (!response.ok || response.redirected) throw new Error('download');
                return response.blob();
            })
            .then(function (blob) {
                var objectUrl = URL.createObjectURL(blob);
                var link = document.createElement('a');
                link.href = objectUrl;
                link.download = fileName || 'document';
                document.body.appendChild(link);
                link.click();
                link.remove();
                setTimeout(function () { URL.revokeObjectURL(objectUrl); }, 1000);
            })
            .catch(function () {
                if (typeof toastr !== 'undefined') toastr.error('The document could not be downloaded.');
            })
            .finally(function () {
                showSpinner($section, false);
                $('.loading').removeClass('show');
            });
    }

    function deleteDocument($section, documentToken) {
        var confirmDelete = function () {
            $.ajax({
                url: '/Documents/Delete',
                type: 'POST',
                data: {
                    token: documentToken,
                    __RequestVerificationToken: token()
                }
            }).done(function (response) {
                if (response && (response.success || response.Success)) {
                    if (typeof toastr !== 'undefined') toastr.success(response.message || response.Message || 'Document removed.');
                    loadList($section);
                } else if (typeof toastr !== 'undefined') {
                    toastr.error((response && (response.message || response.Message)) || 'The document could not be removed.');
                }
            }).fail(function () {
                if (typeof toastr !== 'undefined') toastr.error('The document could not be removed.');
            });
        };

        if (typeof Swal !== 'undefined') {
            Swal.fire({
                title: (window.globalconst && globalconst.deleteConfirmMsg) || 'Are you sure?',
                text: (window.globalconst && globalconst.deleteConscentMsg) || 'This document will be removed from the list.',
                icon: 'warning',
                showCancelButton: true,
                cancelButtonText: (window.globalconst && globalconst.cancelBtnTitle) || 'Cancel',
                confirmButtonText: (window.globalconst && globalconst.cancelBtnInnerText) || 'Yes'
            }).then(function (result) {
                if (result.value) confirmDelete();
            });
        } else {
            confirmDelete();
        }
    }

    function initSection($section) {
        if ($section.data('documents-ready')) return;
        $section.data('documents-ready', true);
        if ($section.attr('data-can-attach') === 'true') {
            addRow($section);
            loadList($section);
        }
    }

    window.DocumentsUi = {
        init: function (root) {
            $(root || document).find('[data-documents-section="true"]').each(function () {
                initSection($(this));
            });
        }
    };

    $(function () {
        window.DocumentsUi.init(document);

        $(document).on('change', '.documents-file', function () {
            var fileName = this.files && this.files[0] ? this.files[0].name : 'Choose file';
            $(this).next('.custom-file-label').addClass('selected').text(fileName);
        });
        $(document).on('click', '.documents-add-row', function () {
            addRow($(this).closest('[data-documents-section="true"]'));
        });
        $(document).on('click', '.documents-remove-row', function () {
            var $section = $(this).closest('[data-documents-section="true"]');
            $(this).closest('.documents-repeater-row').remove();
            if (!$section.find('.documents-repeater-row').length) addRow($section);
        });
        $(document).on('click', '.documents-upload', function () {
            upload($(this).closest('[data-documents-section="true"]'));
        });
        $(document).on('click', '.documents-download', function (event) {
            event.preventDefault();
            downloadDocument(
                $(this).closest('[data-documents-section="true"]'),
                $(this).attr('href'),
                decodeURIComponent($(this).attr('data-file-name') || 'document'));
        });
        $(document).on('click', '.documents-delete', function () {
            deleteDocument($(this).closest('[data-documents-section="true"]'), $(this).attr('data-token'));
        });
    });
})(jQuery);
