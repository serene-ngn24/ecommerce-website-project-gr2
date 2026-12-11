(() => {
    const button = document.getElementById('copy-order-code');
    if (!button) return;
    const feedback = document.getElementById('copy-feedback');
    button.addEventListener('click', async () => {
        try {
            await navigator.clipboard.writeText(button.dataset.code);
            feedback.textContent = 'Đã sao chép';
        } catch {
            feedback.textContent = 'Không thể sao chép tự động. Hãy chọn mã yêu cầu để sao chép.';
            const selection = window.getSelection();
            selection.removeAllRanges();
            const range = document.createRange();
            range.selectNodeContents(document.getElementById('order-code'));
            selection.addRange(range);
        }
    });
})();
