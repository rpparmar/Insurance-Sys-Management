/**
 * Settings page interactions: client-side search, left-nav scroll, and agency gateway save and test posts.
 */
(function ($) {
    'use strict';

    const SECTION_ACTIVATION_OFFSET = 180;
    const SEARCH_DEBOUNCE_MS = 500;
    const HIGHLIGHT_CLASS = 'setting-item-highlight';

    const SettingsPage = {
        $page: $(),
        $search: $(),
        $emptyState: $(),
        $sections: $(),
        $navLinks: $(),
        scrollHandler: null,

        init: function () {
            this.$page = $('#settingsPage');
            if (!this.$page.length) {
                return;
            }

            this.$search = this.$page.find('#txtSearchContent');
            this.$emptyState = this.$page.find('#settingsSearchEmpty');
            this.$sections = this.$page.find('.js-setting-section');
            this.$navLinks = this.$page.find('.js-setting-nav');

            this.bindSearch();
            this.bindNavigation();
            this.bindScrollSpy();
            this.bindActions();
        },

        debounce: function (func, wait) {
            let timeout;
            return function () {
                const context = this;
                const args = arguments;
                clearTimeout(timeout);
                timeout = setTimeout(function () {
                    func.apply(context, args);
                }, wait);
            };
        },

        bindSearch: function () {
            const self = this;
            this.$search.on('keyup', this.debounce(function () {
                self.applySearch($(this).val());
            }, SEARCH_DEBOUNCE_MS));
        },

        applySearch: function (rawQuery) {
            const self = this;
            const query = (rawQuery || '').trim().toLowerCase();
            const $items = this.$page.find('.js-setting-item');
            const $divisions = this.$page.find('.js-setting-division');

            if (!query) {
                $items.removeClass(HIGHLIGHT_CLASS).show();
                $divisions.show();
                this.$sections.show();
                this.$navLinks.closest('.navi-item').show();
                this.$emptyState.addClass('d-none');
                this.scrollToSection(this.$sections.first());
                return;
            }

            $items.each(function () {
                const $item = $(this);
                const extraTerms = $item.attr('data-search-terms') || '';
                const haystack = ($item.text() + ' ' + extraTerms).toLowerCase();
                const isMatch = haystack.indexOf(query) !== -1;
                $item.toggle(isMatch);
                $item.toggleClass(HIGHLIGHT_CLASS, isMatch);
            });

            $divisions.each(function () {
                const $division = $(this);
                const hasMatch = $division.find('.js-setting-item:visible').length > 0;
                $division.toggle(hasMatch);
            });

            const matchingSectionIds = [];
            this.$sections.each(function () {
                const $section = $(this);
                const sectionId = $section.attr('id');
                const hasMatch = $section.find('.js-setting-item:visible').length > 0;
                $section.toggle(hasMatch);
                self.getNavItem(sectionId).toggle(hasMatch);

                if (hasMatch && sectionId) {
                    matchingSectionIds.push(sectionId);
                }
            });

            const hasAnyMatch = matchingSectionIds.length > 0;
            this.$emptyState.toggleClass('d-none', hasAnyMatch);

            if (hasAnyMatch) {
                this.scrollToSection($('#' + matchingSectionIds[0]));
            }
        },

        getNavItem: function (sectionId) {
            return this.$navLinks.filter('[href="#' + sectionId + '"]').closest('.navi-item');
        },

        bindNavigation: function () {
            const self = this;
            this.$navLinks.on('click', function (e) {
                e.preventDefault();
                const href = this.getAttribute('href');
                if (!href) {
                    return;
                }

                const $target = $(href);
                if ($target.length) {
                    self.scrollToSection($target);
                }
            });
        },

        bindScrollSpy: function () {
            this.scrollHandler = this.debounce(this.updateActiveSectionByScroll.bind(this), 50);
            $(window).on('scroll', this.scrollHandler);
        },

        updateActiveSectionByScroll: function () {
            const $visibleSections = this.$sections.filter(':visible');
            const scrollTop = $(window).scrollTop();
            const windowHeight = $(window).height();
            let maxVisibleHeight = 0;
            let activeId = '';

            $visibleSections.each(function () {
                const $section = $(this);
                const offsetTop = $section.offset().top;
                const sectionHeight = $section.outerHeight();
                const visibleTop = Math.max(offsetTop, scrollTop);
                const visibleBottom = Math.min(offsetTop + sectionHeight, scrollTop + windowHeight);
                const visibleHeight = visibleBottom - visibleTop;

                if (visibleHeight > maxVisibleHeight && visibleHeight > 0) {
                    maxVisibleHeight = visibleHeight;
                    activeId = $section.attr('id');
                }
            });

            if (activeId) {
                this.setActiveNav(activeId);
            }
        },

        scrollToSection: function ($section) {
            if (!$section || !$section.length || !$section.is(':visible')) {
                return;
            }

            const self = this;
            if (this.scrollHandler) {
                $(window).off('scroll', this.scrollHandler);
            }

            $('html, body').stop(true, false).animate({
                scrollTop: $section.offset().top - SECTION_ACTIVATION_OFFSET
            }, 500, function () {
                if (self.scrollHandler) {
                    $(window).on('scroll', self.scrollHandler);
                }
                self.setActiveNav($section.attr('id'));
            });
        },

        setActiveNav: function (sectionId) {
            this.$navLinks.removeClass('active');
            this.$navLinks.filter('[href="#' + sectionId + '"]').addClass('active');
        },

        bindActions: function () {
            const self = this;
            this.$page.on('submit', '#frmSettings', function (e) {
                e.preventDefault();
            });

            this.$page.on('click', '#btnSaveSettings', function () {
                self.saveSettings($(this));
            });

            this.$page.on('click', '#btnSendTestEmail', function () {
                self.sendTestEmail($(this));
            });

            this.$page.on('click', '#btnSaveSmsSettings', function () {
                self.saveSmsSettings($(this));
            });

            this.$page.on('click', '#btnSendTestSms', function () {
                self.sendTestSms($(this));
            });

            this.$page.on('click', '#btnSaveWhatsAppSettings', function () {
                self.saveWhatsAppSettings($(this));
            });

            this.$page.on('click', '#btnSendTestWhatsApp', function () {
                self.sendTestWhatsApp($(this));
            });

            this.$page.on('click', '#btnSaveTemplate', function () {
                self.saveTemplate($(this));
            });

            this.$page.on('click', '.js-edit-template', function () {
                self.editTemplate($(this));
            });

            this.$page.on('click', '.js-toggle-template', function () {
                self.toggleTemplate($(this));
            });

            this.$page.on('change', '#smsProviderKey', function () {
                self.toggleSmsProviderFields();
            });

            this.$page.on('change', '#whatsAppProviderKey', function () {
                self.toggleWhatsAppProviderFields();
            });

            this.toggleSmsProviderFields();
            this.toggleWhatsAppProviderFields();
        },

        toggleSmsProviderFields: function () {
            const provider = this.$page.find('#smsProviderKey').val();
            const isGeneric = provider === 'generic';
            this.$page.find('.js-sms-generic').toggle(isGeneric);
            this.$page.find('.js-sms-provider-field').each(function () {
                $(this).toggle($(this).attr('data-provider') === provider);
            });
        },

        toggleWhatsAppProviderFields: function () {
            const provider = this.$page.find('#whatsAppProviderKey').val();
            this.$page.find('.js-whatsapp-provider-field').each(function () {
                $(this).toggle($(this).attr('data-provider') === provider);
            });
        },

        saveSmsSettings: function ($button) {
            const self = this;
            this.setBusy($button, true);
            this.post('/Settings/SaveSmsSettings', this.$page.find('#frmSettings').serialize()).done(function (data, _status, xhr) {
                self.showResult(self.readResult(data, xhr), xhr);
            }).fail(function (xhr) {
                self.showResult(self.readResult(null, xhr), xhr);
            }).always(function () {
                self.setBusy($button, false);
            });
        },

        sendTestSms: function ($button) {
            const self = this;
            const phone = this.$page.find('[name="TestRecipientPhone"]').val();
            const occasion = this.$page.find('#smsTestOccasion').val();
            const provider = this.$page.find('#smsProviderKey').val();
            const url = provider === 'generic' ? '/Settings/SendTestSms' : '/Settings/SendTestSmsWithTemplate';
            this.setBusy($button, true);
            this.post(url, {
                testRecipientPhone: phone,
                testOccasion: occasion
            }).done(function (response, _status, xhr) {
                self.showResult(self.readResult(response, xhr), xhr);
            }).fail(function (xhr) {
                self.showResult(self.readResult(null, xhr), xhr);
            }).always(function () {
                self.setBusy($button, false);
            });
        },

        saveWhatsAppSettings: function ($button) {
            const self = this;
            this.setBusy($button, true);
            this.post('/Settings/SaveWhatsAppSettings', this.$page.find('#frmSettings').serialize()).done(function (data, _status, xhr) {
                self.showResult(self.readResult(data, xhr), xhr);
            }).fail(function (xhr) {
                self.showResult(self.readResult(null, xhr), xhr);
            }).always(function () {
                self.setBusy($button, false);
            });
        },

        sendTestWhatsApp: function ($button) {
            const self = this;
            this.setBusy($button, true);
            this.post('/Settings/SendTestWhatsApp', {
                testRecipientPhone: this.$page.find('[name="TestRecipientPhone"]').val(),
                testOccasion: this.$page.find('#smsTestOccasion').val()
            }).done(function (response, _status, xhr) {
                self.showResult(self.readResult(response, xhr), xhr);
            }).fail(function (xhr) {
                self.showResult(self.readResult(null, xhr), xhr);
            }).always(function () {
                self.setBusy($button, false);
            });
        },

        saveTemplate: function ($button) {
            const self = this;
            this.setBusy($button, true);
            this.post('/Settings/SaveTemplate', {
                AgencyMessageTemplateId: this.$page.find('#templateId').val(),
                Channel: this.$page.find('#templateChannel').val(),
                Occasion: this.$page.find('#templateOccasion').val(),
                ProviderTemplateId: this.$page.find('[name="TemplateProviderId"]').val(),
                BodyText: this.$page.find('[name="TemplateBodyText"]').val(),
                VariableOrder: this.$page.find('[name="TemplateVariableOrder"]').val(),
                IsActive: true
            }).done(function (data, _status, xhr) {
                self.showResult(self.readResult(data, xhr), xhr);
                if (data && data.success) {
                    window.location.reload();
                }
            }).fail(function (xhr) {
                self.showResult(self.readResult(null, xhr), xhr);
            }).always(function () {
                self.setBusy($button, false);
            });
        },

        editTemplate: function ($button) {
            this.$page.find('#templateId').val($button.attr('data-id'));
            this.$page.find('#templateChannel').val($button.attr('data-channel'));
            this.$page.find('#templateOccasion').val($button.attr('data-occasion'));
            this.$page.find('[name="TemplateProviderId"]').val($button.attr('data-provider-id'));
            this.$page.find('[name="TemplateBodyText"]').val($button.attr('data-body'));
            this.$page.find('[name="TemplateVariableOrder"]').val($button.attr('data-order'));
        },

        toggleTemplate: function ($button) {
            const self = this;
            this.post('/Settings/SetTemplateActive', {
                templateId: $button.attr('data-id'),
                isActive: $button.attr('data-active')
            }).done(function (data, _status, xhr) {
                self.showResult(self.readResult(data, xhr), xhr);
                if (data && data.success) {
                    window.location.reload();
                }
            }).fail(function (xhr) {
                self.showResult(self.readResult(null, xhr), xhr);
            });
        },

        post: function (url, data) {
            const token = this.$page.find('input[name="__RequestVerificationToken"]').val();
            return $.ajax({
                url: url,
                type: 'POST',
                data: data,
                headers: { 'RequestVerificationToken': token }
            });
        },

        readResult: function (data, xhr) {
            if (data && typeof data.success === 'boolean') {
                return data;
            }

            const body = xhr && xhr.responseJSON;
            if (body && typeof body.success === 'boolean') {
                return body;
            }

            if (body && body.message) {
                return { success: false, message: body.message };
            }

            return null;
        },

        showResult: function (result, xhr) {
            if (!result) {
                const status = xhr ? xhr.status : 0;
                const responseUrl = xhr && xhr.responseURL ? xhr.responseURL : '';
                const isAccessDenied = status === 401
                    || status === 403
                    || responseUrl.indexOf('AccessDenied') !== -1;
                if (isAccessDenied) {
                    window.location = '/Account/AccessDenied';
                    return;
                }

                toastr.error('Unable to complete the settings request.');
                return;
            }

            if (result.success) {
                toastr.success(result.message || 'Saved.');
                return;
            }

            toastr.error(result.message || 'Unable to complete the settings request.');
        },

        formValidator: function () {
            const $form = this.$page.find('#frmSettings');
            return $form.data('validator') || $form.validate();
        },

        fieldsAreValid: function (selector) {
            const validator = this.formValidator();
            let isValid = true;
            this.$page.find(selector).each(function () {
                if (!this.name || !validator.element(this)) {
                    if (this.name) {
                        isValid = false;
                    }
                }
            });
            return isValid;
        },

        showFieldErrors: function (errors) {
            if (!errors) {
                return false;
            }

            this.formValidator().showErrors(errors);
            return true;
        },

        saveSettings: function ($button) {
            const self = this;
            if (!this.fieldsAreValid('#emailSettings .js-setting-division:first input, #emailSettings .js-setting-division:first textarea')) {
                return;
            }

            const $testRecipient = this.$page.find('[name="TestRecipientEmail"]');
            $testRecipient.removeClass('input-validation-error');
            this.$page.find('[data-valmsg-for="TestRecipientEmail"]').empty().removeClass('field-validation-error').addClass('field-validation-valid');

            const formData = this.$page.find('#frmSettings').serialize();
            this.setBusy($button, true);
            this.post('/Settings/SaveEmailSettings', formData).done(function (data, _status, xhr) {
                const emailResult = self.readResult(data, xhr);
                self.post('/Settings/SaveSmsSettings', formData).done(function (smsData, _smsStatus, smsXhr) {
                    const smsResult = self.readResult(smsData, smsXhr);
                    if (emailResult && emailResult.success && smsResult && smsResult.success) {
                        self.showResult(smsResult, smsXhr);
                        return;
                    }

                    if (emailResult && !emailResult.success) {
                        self.showResult(emailResult, xhr);
                    }

                    if (smsResult && !smsResult.success) {
                        self.showResult(smsResult, smsXhr);
                    }
                }).fail(function (smsXhr) {
                    if (emailResult && emailResult.success) {
                        toastr.success(emailResult.message || 'Saved.');
                    }

                    self.showResult(self.readResult(null, smsXhr), smsXhr);
                });
            }).fail(function (xhr) {
                if (self.showFieldErrors(xhr.responseJSON && xhr.responseJSON.errors)) {
                    return;
                }

                self.showResult(self.readResult(null, xhr), xhr);
            }).always(function () {
                self.setBusy($button, false);
            });
        },

        sendTestEmail: function ($button) {
            const self = this;
            const $field = this.$page.find('[name="TestRecipientEmail"]');
            if (!$field.length || !this.formValidator().element($field[0])) {
                return;
            }

            this.setBusy($button, true);
            this.post('/Settings/SendTestEmail', {
                testRecipientEmail: $field.val()
            }).done(function (response, _status, xhr) {
                self.showResult(self.readResult(response, xhr), xhr);
            }).fail(function (xhr) {
                if (self.showFieldErrors(xhr.responseJSON && xhr.responseJSON.errors)) {
                    return;
                }

                self.showResult(self.readResult(null, xhr), xhr);
            }).always(function () {
                self.setBusy($button, false);
            });
        },

        setBusy: function ($button, isBusy) {
            $button.prop('disabled', isBusy);
        }
    };

    $(function () {
        SettingsPage.init();
    });
})(jQuery);
