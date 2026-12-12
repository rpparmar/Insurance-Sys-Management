"use strict";

$(function () {
    var myDropzone = new Dropzone('#kt_import_dropzone', {
        url: '/CustomerImport/Upload',
        paramName: 'file',
        maxFiles: 1,
        maxFilesize: 5,
        acceptedFiles: '.xlsx',
        addRemoveLinks: true,
        autoProcessQueue: false,
        headers: {
            'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
        },
        dictDefaultMessage: '',
        init: function () {
            var dz = this;

            dz.on('addedfile', function () {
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
