// The values are needed only for exact amounts and percentages. The server checks everything.
$(function () {
    const splitType = $('#SplitType');

    function showSplitValues() {
        const equal = splitType.val() === 'Equal';
        $('[data-split-value]').toggle(!equal);
        // A hidden field is not sent, so a leftover value cannot block the form.
        $('[data-split-value] input').prop('disabled', equal);
        $('[data-split-label]').text(splitType.val() === 'Percentage' ? 'Procent (%)' : 'Suma');
    }

    splitType.on('change', showSplitValues);
    showSplitValues();
});
