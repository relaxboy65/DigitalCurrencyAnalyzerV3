// user-receipt-upload.js

async function loadUserReceipts() {
    const wrap = document.getElementById("contentWrap") || document.body;
    wrap.innerHTML = "⏳ در حال بارگذاری...";

    try {
        const res = await fetch("/api/subscription/receipts", {
            headers: { "Authorization": "Bearer " + localStorage.getItem("jwt") }
        });

        if (!res.ok) {
            wrap.innerHTML = `<p style="color:red">❌ خطا در دریافت فیش‌ها</p>`;
            return;
        }

        const data = await res.json();

        // --- 🔹 دکمه ارسال فیش در بالای جدول
        let html = `
        <div style="display:flex; justify-content:space-between; align-items:center;">
            <h2>📑 فیش‌های ارسال‌شده</h2>
            <button onclick="showUploadForm()" class="btn-primary" style="padding:6px 10px; border-radius:6px; cursor:pointer;">
                📤 ارسال فیش تمدید
            </button>
        </div>

        <table class="table" style="width:100%; border-collapse:collapse; margin-top:12px">
            <thead>
                <tr>
                    <th style="border:1px solid #ccc; padding:8px">شناسه</th>
                    <th style="border:1px solid #ccc; padding:8px">فایل</th>
                    <th style="border:1px solid #ccc; padding:8px">تاریخ بارگذاری</th>
                    <th style="border:1px solid #ccc; padding:8px">وضعیت</th>
                    <th style="border:1px solid #ccc; padding:8px">توضیحات ادمین</th>
                </tr>
            </thead>
            <tbody>
        `;

        if (!data || data.length === 0) {
            html += `
            <tr>
                <td colspan="5" style="padding:12px; text-align:center">
                    هیچ فیشی ارسال نشده است
                </td>
            </tr>`;
        } else {
            data.forEach(r => {
                const uploaded = r.uploadedAt
                    ? new Date(r.uploadedAt).toLocaleString("fa-IR")
                    : "-";

                let statusFa = "نامشخص";
                let statusColor = "black";

                if (r.status) {
                    switch (r.status.toLowerCase()) {
                        case "approved":
                            statusFa = "✅ تایید شده";
                            statusColor = "green";
                            break;
                        case "rejected":
                            statusFa = "❌ رد شده";
                            statusColor = "red";
                            break;
                        case "pending":
                        default:
                            statusFa = "⌛ در حال بررسی";
                            statusColor = "orange";
                            break;
                    }
                }

                html += `
                <tr>
                    <td style="border:1px solid #ccc; padding:8px">${r.id}</td>
                    <td style="border:1px solid #ccc; padding:8px">
                        ${r.filePath ? `<a href="${r.filePath}" target="_blank">مشاهده</a>` : "-"}
                    </td>
                    <td style="border:1px solid #ccc; padding:8px">${uploaded}</td>
                    <td style="border:1px solid #ccc; padding:8px; color:${statusColor}">${statusFa}</td>
                    <td style="border:1px solid #ccc; padding:8px">${r.adminNote ?? "-"}</td>
                </tr>`;
            });
        }

        html += `</tbody></table>`;
        wrap.innerHTML = html;

    } catch (err) {
        console.error("Receipts load error:", err);
        wrap.innerHTML = `<p style="color:red">❌ خطای ارتباط با سرور</p>`;
    }
}

// 🔹 نمایش فرم ارسال فیش
function showUploadForm() {
    const wrap = document.getElementById("contentWrap");
    const formHtml = `
      <div class="box" style="padding:15px; border:1px solid #ccc; border-radius:8px;">
        <h3>📤 ارسال فیش تمدید اشتراک</h3>
        <input type="file" id="receiptFile" accept="image/*,application/pdf" style="margin-top:10px">
        <br><br>
        <button onclick="uploadReceipt()" class="btn-primary" style="margin-right:10px;">ارسال</button>
        <button onclick="loadUserReceipts()" style="margin-left:10px;">بازگشت</button>
      </div>
    `;
    wrap.innerHTML = formHtml;
}

// 🔹 آپلود فیش برای بررسی ادمین
async function uploadReceipt() {
    const fileInput = document.getElementById("receiptFile");
    if (!fileInput.files.length) {
        alert("لطفاً فایلی انتخاب کنید");
        return;
    }

    const formData = new FormData();
    formData.append("file", fileInput.files[0]);

    try {
        const res = await fetch("/api/subscription/upload", {
            method: "POST",
            headers: { "Authorization": "Bearer " + localStorage.getItem("jwt") },
            body: formData
        });

        const text = await res.text();
        if (res.ok) {
            alert("✅ فیش با موفقیت ارسال شد");
            loadUserReceipts();
        } else {
            alert("❌ خطا: " + text);
        }
    } catch (err) {
        console.error("Upload error:", err);
        alert("❌ خطا در ارسال به سرور");
    }
}

// اجرای اولیه
loadUserReceipts();
