// 新增和修改頁的金額試算，存進資料庫的金額還是由 API 計算。
// 算法要和 FeeCalculator 一樣。JavaScript 的小數會有誤差（0.1 + 0.2 不等於 0.3），
// 所以先轉成整數再用 BigInt 算。
(function () {
    'use strict';

    const preview = document.getElementById('feePreview');

    // 舊瀏覽器沒有 BigInt，就不顯示試算
    if (!preview || typeof BigInt !== 'function') {
        return;
    }

    const priceInput = document.getElementById('Price');
    const feeRateInput = document.getElementById('FeeRate');
    const quantityInput = document.getElementById('PurchaseQuantity');
    const hint = document.getElementById('feePreviewHint');
    const result = document.getElementById('feePreviewResult');
    const feeLine = document.getElementById('feePreviewFee');
    const totalLine = document.getElementById('feePreviewTotal');

    // 10 的 n 次方
    function pow10(n) {
        return BigInt(10) ** BigInt(n);
    }

    // 把欄位的值轉成整數，例如價格 "35.5" 會變成 { value: 3550, scale: 2 }。
    // 小數位數看欄位的 step，沒填或格式不對回傳 null。
    function readScaled(input) {
        const step = input.getAttribute('step') || '1';
        const scale = (step.split('.')[1] || '').length;
        const match = /^(\d+)(?:\.(\d+))?$/.exec(input.value.trim());

        if (!match || !input.validity.valid) {
            return null;
        }

        const fraction = match[2] || '';
        if (fraction.length > scale) {
            return null;
        }

        return { value: BigInt(match[1] + fraction.padEnd(scale, '0')), scale: scale };
    }

    // 四捨五入到整數，也就是加 0.5 再捨去小數
    function roundToInteger(value, scale) {
        if (scale === 0) {
            return value;
        }
        return (value + pow10(scale) / BigInt(2)) / pow10(scale);
    }

    // 轉成顯示用的文字，例如 (1234550, 2) 會變成 "12,345.5"
    function format(value, scale) {
        const divisor = pow10(scale);
        const integerPart = (value / divisor).toString().replace(/\B(?=(\d{3})+(?!\d))/g, ',');
        const fractionPart = scale === 0
            ? ''
            : (value % divisor).toString().padStart(scale, '0').replace(/0+$/, '');

        return fractionPart ? integerPart + '.' + fractionPart : integerPart;
    }

    // 有小數的話，後面加上四捨五入的金額
    function describe(rawValue, scale, rounded) {
        if (rawValue % pow10(scale) === BigInt(0)) {
            return format(rounded, 0) + ' 元';
        }
        return format(rawValue, scale) + '，四捨五入為 ' + format(rounded, 0) + ' 元';
    }

    function updatePreview() {
        const price = readScaled(priceInput);
        const feeRate = readScaled(feeRateInput);
        const quantity = readScaled(quantityInput);

        if (!price || !feeRate || !quantity) {
            hint.hidden = false;
            result.hidden = true;
            return;
        }

        // 小計 = 價格 × 數量
        const subtotal = price.value * quantity.value;

        // 總手續費用 = 小計 × 手續費率
        const feeScale = price.scale + feeRate.scale;
        const rawFee = subtotal * feeRate.value;
        const totalFee = roundToInteger(rawFee, feeScale);

        // 預計扣款總金額 = 小計 + 總手續費用
        const rawTotal = subtotal + totalFee * pow10(price.scale);
        const totalAmount = roundToInteger(rawTotal, price.scale);

        const priceTimesQuantity = format(price.value, price.scale) + ' × ' + format(quantity.value, quantity.scale);

        feeLine.textContent = '總手續費用（試算）：' + priceTimesQuantity + ' × ' + format(feeRate.value, feeRate.scale)
            + ' = ' + describe(rawFee, feeScale, totalFee);
        totalLine.textContent = '預計扣款總金額（試算）：' + priceTimesQuantity + ' + ' + format(totalFee, 0)
            + ' = ' + describe(rawTotal, price.scale, totalAmount);

        hint.hidden = true;
        result.hidden = false;
    }

    [priceInput, feeRateInput, quantityInput].forEach(function (input) {
        input.addEventListener('input', updatePreview);
    });

    // 修改頁一打開就有資料，先算一次
    preview.hidden = false;
    updatePreview();
})();
