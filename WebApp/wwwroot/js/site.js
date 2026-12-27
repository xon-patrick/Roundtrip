// A form with a data-confirm message is sent only after the user accepts it.
$(document).on('submit', 'form[data-confirm]', function (e) {
    if (!confirm(this.dataset.confirm)) {
        e.preventDefault();
    }
});
