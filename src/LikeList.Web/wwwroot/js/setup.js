// 資料庫設定頁使用的程式。
// 選擇 Windows 驗證時，隱藏用不到的帳號和密碼欄位。
// 建立資料庫可能要幾秒鐘，所以送出後停用按鈕並顯示「設定中」，避免重複送出。
// 網站的 CSP 不允許在頁面中直接寫 script，所以寫成獨立的檔案。
(function () {
    'use strict';

    const form = document.getElementById('setupForm');
    const sqlLoginFields = document.getElementById('sqlLoginFields');
    const submitButton = document.getElementById('setupSubmit');
    const authRadios = form.querySelectorAll('input[name="UseWindowsAuthentication"]');

    function updateLoginFields() {
        const selected = form.querySelector('input[name="UseWindowsAuthentication"]:checked');
        const useWindows = selected !== null && selected.value.toLowerCase() === 'true';

        // 隱藏的欄位不會檢查，jQuery Validation 預設會略過
        sqlLoginFields.hidden = useWindows;
    }

    authRadios.forEach(function (radio) {
        radio.addEventListener('change', updateLoginFields);
    });
    updateLoginFields();

    form.addEventListener('submit', function () {
        // 檢查沒通過時表單不會送出，按鈕要維持可以按
        if (window.jQuery && !window.jQuery(form).valid()) {
            return;
        }

        submitButton.disabled = true;
        submitButton.textContent = '設定中，請稍候…';
    });
})();
