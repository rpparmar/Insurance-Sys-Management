"use strict";

$(function () {
    $('#kt_import_download').on('click', function () {
        downloadTemplate($(this));
    });

    var myDropzone = new Dropzone('#kt_import_dropzone', {
        url: '/CustomerImport/Upload',
        paramName: 'file',
        maxFiles: 1,
        maxFilesize: 5,
        acceptedFiles: '.xls,.xlsx',
        addRemoveLinks: true,
        dictInvalidFileType: 'Only .xls and .xlsx files can be imported.',
        dictRemoveFile: '',
        autoProcessQueue: false,
        headers: {
            'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
        },
        dictDefaultMessage: '',
        init: function () {
            var dz = this;

            dz.on('addedfile', function (file) {
                var removeLink = file.previewElement && file.previewElement.querySelector('[data-dz-remove]');
                if (removeLink) {
                    removeLink.innerHTML = '<i class="fas fa-times" aria-hidden="true"></i>';
                    removeLink.setAttribute('aria-label', 'Remove file');
                    removeLink.setAttribute('title', 'Remove file');
                }
                $('#kt_import_submit').prop('disabled', false);
            });

            dz.on('removedfile', function () {
                if (dz.files.length === 0) {
                    $('#kt_import_submit').prop('disabled', true);
                }
            });

            dz.on('maxfilesexceeded', function (file) {
                dz.removeAllFiles();
                dz.addFile(file);
            });

            $('#kt_import_submit').on('click', function () {
                if (dz.files.length === 0) return;
                $(this).prop('disabled', true)
                       .html('<span class="spinner spinner-white spinner-sm mr-3"></span>Uploading…');
                dz.processQueue();
            });

            dz.on('success', function (file, response) {
                dz.removeAllFiles();
                $('#kt_import_submit').prop('disabled', false)
                                     .html('<i class="fas fa-upload"></i> Start Import');
                $('#kt_import_count').text(response.imported || 0);
                $('#kt_import_skipped').text(response.skipped || 0);
                var $errs = $('#kt_import_errors');
                $('#kt_import_error_list').empty();
                if (response.errors && response.errors.length > 0) {
                    $.each(response.errors, function (i, msg) {
                        $('#kt_import_error_list').append(
                            '<li>' + $('<div>').text(msg).html() + '</li>'
                        );
                    });
                    $errs.show();
                } else {
                    $errs.hide();
                }
                $('#kt_import_result').show();
            });

            dz.on('error', function (file, message) {
                dz.removeAllFiles();
                $('#kt_import_submit').prop('disabled', false)
                                     .html('<i class="fas fa-upload"></i> Start Import');
                toastr.error(
                    typeof message === 'string' ? message : 'Upload failed. Please try again.'
                );
            });
        }
    });
});

/**
 * Downloads the template without navigating away, so the page loader can stop when the file arrives.
 */
function downloadTemplate($button) {
    if ($button.prop('disabled')) {
        return;
    }

    var downloadUrl = $button.data('download-url');
    var fallbackName = $button.data('file-name') || 'CustomerImportTemplate.xlsx';
    $button.prop('disabled', true);
    $('.loading').addClass('show');

    fetch(downloadUrl, { credentials: 'same-origin' })
        .then(function (response) {
            if (!response.ok || response.redirected) {
                throw new Error('Download failed');
            }

            var fileName = templateFileName(response.headers.get('Content-Disposition'), fallbackName);
            return response.blob().then(function (blob) {
                return { blob: blob, fileName: fileName };
            });
        })
        .then(function (file) {
            var url = URL.createObjectURL(file.blob);
            var link = document.createElement('a');
            link.href = url;
            link.download = file.fileName;
            document.body.appendChild(link);
            link.click();
            link.remove();
            setTimeout(function () {
                URL.revokeObjectURL(url);
            }, 1000);
        })
        .catch(function () {
            toastr.error('The template could not be downloaded. Please try again.');
        })
        .finally(function () {
            $('.loading').removeClass('show');
            $button.prop('disabled', false);
        });
}

/** Reads the workbook name from Content-Disposition, or uses the fallback. */
function templateFileName(disposition, fallbackName) {
    if (!disposition) {
        return fallbackName;
    }

    var encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition);
    if (encoded) {
        return decodeURIComponent(encoded[1].trim());
    }

    var plain = /filename="?([^";]+)"?/i.exec(disposition);
    return plain ? plain[1].trim() : fallbackName;
}
