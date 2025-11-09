// user-analysis.js

const TIMEFRAMES = [
    { value: "5min", label: "۵ دقیقه", default: true },
    { value: "15min", label: "۱۵ دقیقه", default: true },
    { value: "30min", label: "۳۰ دقیقه", default: true },
    { value: "1h", label: "۱ ساعت", default: true },   // نمایش 1h
    { value: "4h", label: "۴ ساعت", default: true }    // نمایش 4h
];

// ensure grid CSS override is present (forces two columns)
(function ensureTfGridStyles() {
    if (document.getElementById("tf-grid-override")) return;
    const css = `
      #timeframesGrid {
        display: grid !important;
        grid-template-columns: repeat(2, minmax(120px, 1fr)) !important;
        column-gap: 10px !important;
        row-gap: 8px !important;
        align-items: center !important;
      }
      #timeframesGrid .tf-item {
        display: flex !important;
        align-items: center !important;
        gap: 6px !important;
        padding: 6px 8px !important;
        border-radius: 6px !important;
        background: #fbfbfb !important;
        border: 1px solid #eee !important;
      }
    `;
    const s = document.createElement("style");
    s.id = "tf-grid-override";
    s.appendChild(document.createTextNode(css));
    document.head.appendChild(s);
})();


// فرمت اعداد فارسی با دو رقم اعشار
function fmt(n) {
    if (n === null || n === undefined) return "-";
    const num = Number(n);
    if (Number.isNaN(num)) return "-";
    return num.toLocaleString("fa-IR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
}

// رندر فرم تحلیل
function renderAnalysisForm() {
    const wrap = document.getElementById("contentWrap");
    if (!wrap) return;

    wrap.innerHTML = `
    <div class="box">
      <h2>🔎 تحلیل ارز</h2>
      <label>انتخاب ارز:</label>
      <select id="symbolSelect" class="input"></select>

      <h3>انتخاب تایم‌فریم‌ها:</h3>
      <div id="timeframesGrid" class="tf-grid"></div>

      <div style="margin-top:10px">
        <button id="analyzeBtn" class="btn-add">بررسی ارز</button>
      </div>
    </div>

    <!-- خروجی تحلیل -->
    <div id="analysisResult" style="margin-top:20px"></div>
  `;

    loadSymbols();
    renderTimeframes();

    document.getElementById("analyzeBtn").addEventListener("click", loadAnalysis);
}

// رندر تایم‌فریم‌ها
function renderTimeframes() {
    const grid = document.getElementById("timeframesGrid");
    if (!grid) return;

    grid.innerHTML = ""; // clear
    // inline fallback (اگر باز هم CSS خارجی باعث override شد، این کمک می‌کند)
    grid.style.display = "grid";
    grid.style.gridTemplateColumns = "repeat(2, minmax(120px, 1fr))";
    grid.style.columnGap = "10px";
    grid.style.rowGap = "8px";
    grid.style.alignItems = "center";

    TIMEFRAMES.forEach(tf => {
        const id = `tf-${tf.value}`;
        const label = document.createElement("label");
        label.className = "tf-item";

        label.innerHTML = `
            <input type="checkbox" id="${id}" value="${tf.value}" ${tf.default ? "checked" : ""}>
            <span>${tf.label}</span>
        `;
        grid.appendChild(label);
    });
}




// گرفتن لیست ارزها
async function loadSymbols() {
    const select = document.getElementById("symbolSelect");
    if (!select) return;

    select.innerHTML = `<option>⏳ در حال بارگذاری...</option>`;

    try {
        const res = await fetch("/api/currencies", {
            headers: { "Authorization": "Bearer " + localStorage.getItem("jwt") }
        });
        if (!res.ok) throw new Error("خطا در دریافت ارزها");

        const data = await res.json();
        select.innerHTML = "";

        // 👇 اصلاح این بخش:
        data.forEach(item => {
            const opt = document.createElement("option");
            // اگر ساختار پاسخ {"symbol": "...", "name": "..."} است:
            opt.value = item.symbol;
            opt.textContent = item.name ? `${item.name} (${item.symbol})` : item.symbol;
            select.appendChild(opt);
        });

    } catch (err) {
        console.error("loadSymbols error:", err);
        select.innerHTML = `<option value="">❌ خطا در بارگذاری ارزها</option>`;
    }
}


// اجرای تحلیل
async function loadAnalysis() {
    const symbol = document.getElementById("symbolSelect").value;
    const timeframes = Array.from(document.querySelectorAll("#timeframesGrid input[type=checkbox]:checked"))
        .map(cb => cb.value);

    if (timeframes.length === 0) {
        alert("لطفاً حداقل یک تایم‌فریم انتخاب کنید");
        return;
    }

    const resultDiv = document.getElementById("analysisResult");
    resultDiv.innerHTML = "⏳ در حال تحلیل...";

    try {
        const res = await fetch("/api/analysis/run", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "Authorization": "Bearer " + localStorage.getItem("jwt")
            },
            body: JSON.stringify({ symbol, timeframes })
        });

        if (!res.ok) {
            resultDiv.innerHTML = `<p style="color:red">❌ خطا در دریافت تحلیل</p>`;
            return;
        }

        const data = await res.json();
        const currentPrice = data.currentPrice ?? data.results?.[0]?.entry ?? 0;
        const currentTimeTehran = data.currentTimeTehran ?? "";

        // بخش اول: اطلاعات کلی
        let part1 = `
      <div class="box">
        <h3>قیمت لحظه‌ای: ${fmt(currentPrice)} — زمان (تهران): ${currentTimeTehran}</h3>
        <h3>نام ارز تحت بررسی ${symbol}</h3>
      </div>
    `;

        // بخش دوم: تایم‌فریم‌ها (دو ستونه)
        let part2 = `<div class="analysis-grid">`;
        data.results.forEach(r => {
            part2 += `
        <div class="box">
          <h4>📊 تایم‌فریم ${r.timeframe}</h4>
          <p>RSI: ${fmt(r.rsi)}</p>
          <p>EMA14/50: ${fmt(r.ema14)} / ${fmt(r.ema50)}</p>
          <p>MACD: ${fmt(r.macd)} / ${fmt(r.macdSignal)}</p>
          <p>سیگنال: ${r.signal}</p>
        </div>
      `;
        });
        part2 += `</div>`;

        // بخش سوم: نتیجه نهایی و هشدارها
        const isFinalHold = (data.finalSignal || "").includes("HOLD");
        let part3 = `
      <div class="box">
        <h3>📌 نتیجه نهایی: ${data.finalSignal}</h3>
        ${isFinalHold ? "" : `
          <p>🎯 Entry: ${fmt(data.results?.[0]?.entry)}</p>
          <p>🎯 TP1: ${fmt(data.results?.[0]?.tp1)}</p>
          <p>🎯 TP2: ${fmt(data.results?.[0]?.tp2)}</p>
          <p>🛑 SL: ${fmt(data.results?.[0]?.sl)}</p>
        `}
      </div>
    `;

        if (data.results?.[0]?.warnings?.length) {
            part3 += `<div class="box"><h3>⚠️ هشدارها:</h3><ul>`;
            data.results[0].warnings.forEach(w => part3 += `<li>${w}</li>`);
            part3 += `</ul></div>`;
        }

        // ترکیب سه بخش
        resultDiv.innerHTML = part1 + part2 + part3;

    } catch (err) {
        console.error("Analysis error:", err);
        resultDiv.innerHTML = `<p style="color:red">❌ خطای ارتباط با سرور</p>`;
    }
}


// اجرای اولیه
document.addEventListener("DOMContentLoaded", renderAnalysisForm);
