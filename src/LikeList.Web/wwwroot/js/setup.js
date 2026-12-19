// 資料庫設定頁：選 Windows 驗證時隱藏帳號密碼，送出後停用按鈕避免重複送出
(function () {
    'use strict';

    const form = document.getElementById('setupForm');
    const sqlLoginFields = document.getElementById('sqlLoginFields');
    const submitButton = document.getElementById('setupSubmit');
    const authRadios = form.querySelectorAll('input[name="UseWindowsAuthentication"]');

    function updateLoginFields() {
        const selected = form.querySelector('input[name="UseWindowsAuthentication"]:checked');
        const useWindows = selected !== null && selected.value.toLowerCase() === 'true';

        // jQuery Validation 不會檢查隱藏的欄位
        sqlLoginFields.hidden = useWindows;
    }

    authRadios.forEach(function (radio) {
        radio.addEventListener('change', updateLoginFields);
    });
    updateLoginFields();

    form.addEventListener('submit', function () {
        // 檢查沒通過不會送出，按鈕不能停用
        if (window.jQuery && !window.jQuery(form).valid()) {
            return;
        }

        submitButton.disabled = true;
        submitButton.textContent = '設定中，請稍候…';
    });
})();
