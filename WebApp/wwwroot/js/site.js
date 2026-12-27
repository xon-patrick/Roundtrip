// A form with a data-confirm message is sent only after the user accepts it.
$(document).on('submit', 'form[data-confirm]', function (e) {
    if (!confirm(this.dataset.confirm)) {
        e.preventDefault();
    }
});

// A form with data-disable-on-submit is sent once: its buttons stay disabled until the next page.
// Registered after the data-confirm handler, so a cancelled dialog leaves them enabled.
$(document).on('submit', 'form[data-disable-on-submit]', function (e) {
    if (!e.isDefaultPrevented()) {
        $(this).find('[type=submit]').prop('disabled', true);
    }
});

// The browser can restore a page from its cache with the buttons still disabled.
$(window).on('pageshow', function () {
    $('form[data-disable-on-submit] [type=submit]').prop('disabled', false);
});
