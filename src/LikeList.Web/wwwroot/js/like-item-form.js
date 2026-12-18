// 新增和修改頁的金額試算。
// 輸入價格、手續費率和數量時，馬上顯示總手續費用和預計扣款總金額，方便儲存前先確認。
// 這裡只是試算，存進資料庫的金額由 Application Server 的 FeeCalculator 計算。
//
// 算法和 FeeCalculator 相同：
//   總手續費用     = 四捨五入( 價格 × 數量 × 手續費率 )
//   預計扣款總金額 = 四捨五入( 價格 × 數量 + 總手續費用 )
//
// JavaScript 的小數運算有誤差（例如 0.1 + 0.2 會得到 0.30000000000000004），直接相乘可能差 1 元。
// 所以先把輸入轉成整數（價格以「分」、手續費率以「萬分之一」為單位），再用 BigInt 計算，結果才會和伺服器一樣。
// 網站的 CSP 不允許在頁面中直接寫 script，所以寫成獨立的檔案。
(function () {
    'use strict';

    const preview = document.getElementById('feePreview');

    // 很舊的瀏覽器沒有 BigInt，就不顯示試算，表單還是可以送出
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

    // 10 的 n 次方（BigInt）
    function pow10(n) {
        return BigInt(10) ** BigInt(n);
    }

    // 讀取欄位的值，放大 10 的 scale 次方變成整數，例如價格 "35.5" 會變成 { value: 3550, scale: 2 }。
    // 小數位數由欄位的 step 決定，價格 0.01 是 2 位、手續費率 0.0001 是 4 位、數量 1 是 0 位。
    // 空白、格式不對或超出範圍時回傳 null。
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

    // 四捨五入到整數。金額不會是負數，所以加上 0.5 後無條件捨去就可以
    function roundToInteger(value, scale) {
        if (scale === 0) {
            return value;
        }
        return (value + pow10(scale) / BigInt(2)) / pow10(scale);
    }

    // 轉成顯示用的文字，整數加上千分位，小數去掉結尾的 0，例如 (1234550, 2) 會變成 "12,345.5"
    function format(value, scale) {
        const divisor = pow10(scale);
        const integerPart = (value / divisor).toString().replace(/\B(?=(\d{3})+(?!\d))/g, ',');
        const fractionPart = scale === 0
            ? ''
            : (value % divisor).toString().padStart(scale, '0').replace(/0+$/, '');

        return fractionPart ? integerPart + '.' + fractionPart : integerPart;
    }

    // 算式的結果剛好是整數就直接顯示，不是的話再加上四捨五入後的金額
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

        // 小計 = 價格 × 數量，小數位數和價格相同
        const subtotal = price.value * quantity.value;

        // 總手續費用 = 小計 × 手續費率，小數位數是價格加上費率的位數，再四捨五入到元
        const feeScale = price.scale + feeRate.scale;
        const rawFee = subtotal * feeRate.value;
        const totalFee = roundToInteger(rawFee, feeScale);

        // 預計扣款總金額 = 小計 + 總手續費用，再四捨五入到元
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

    // 修改頁一打開就有資料，所以先算一次
    preview.hidden = false;
    updatePreview();
})();
