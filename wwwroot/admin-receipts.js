// admin-receipts.js

function getJwt() {
    return localStorage.getItem("jwt");
}

async function loadReceipts() {
    const jwtToken = getJwt();
    if (!jwtToken) {
        alert("توکن یافت نشد، لطفاً دوباره وارد شوید");
        window.location.href = "/login.html";
        return;
    }

    const res = await fetch("/api/admin/receipts", {
        headers: { "Authorization": "Bearer " + jwtToken }
    });

    if (!res.ok) {
        const text = await res.text();
        console.error("خطا:", res.status, text);
        document.getElementById("contentWrap").innerHTML =
            `<p style="color:red">خطا در دریافت فیش‌ها: ${res.status}</p>`;
        return;
    }

    let receipts = await res.json();

    // 🔹 مرتب‌سازی بر اساس تاریخ (جدیدترین در بالا)
    receipts.sort((a, b) => new Date(b.uploadedAt) - new Date(a.uploadedAt));

    // 🔹 ساخت جدول HTML
    let html = `
    <h2>مدیریت فیش‌های واریزی</h2>
    <table>
      <thead>
        <tr>
          <th>شناسه</th>
          <th>کاربر</th>
          <th>فایل</th>
          <th>تاریخ بارگذاری</th>
          <th>وضعیت</th>
          <th>روزهای اضافه</th>
          <th>نظر ادمین</th>
          <th>عملیات</th>
        </tr>
      </thead>
      <tbody>
  `;

    receipts.forEach(r => {
        const uploaded = r.uploadedAt
            ? new Date(r.uploadedAt).toLocaleString("fa-IR")
            : "-";
        const statusFa = translateStatus(r.status);

        // 🔹 اگر فیش تأیید شده است، روزهای اضافه را نمایش بده
        if (r.status?.toLowerCase() === "approve" || r.status?.toLowerCase() === "approved" || r.status?.toLowerCase() === "reject" || r.status?.toLowerCase() === "rejected") {
            html += `
        <tr>
          <td>${r.id}</td>
          <td>${r.username}</td>
          <td>${r.filePath ? `<a href="${r.filePath}" target="_blank">مشاهده</a>` : "-"}</td>
          <td>${uploaded}</td>
          <td style="color:green">${statusFa}</td>
          <td>${r.daysAdded ?? 0}</td>
          <td>${r.adminNote}</td>
          <td>-</td>
        </tr>
      `;
        } else {
            // 🔹 اگر هنوز تایید نشده → دکمه‌های رد و تایید نمایش بده
            html += `
        <tr>
          <td>${r.id}</td>
          <td>${r.username}</td>
          <td>${r.filePath ? `<a href="${r.filePath}" target="_blank">مشاهده</a>` : "-"}</td>
          <td>${uploaded}</td>
          <td>${statusFa}</td>
          <td><input type="number" id="days_${r.id}" value="0" style="width:70px"></td>
          <td></td>
          <td style="white-space: nowrap; width:1%">
          <button onclick="approveReceipt(${r.id})">✅ تأیید</button>
          <button onclick="rejectReceipt(${r.id})">❌ رد</button>
          </td>
        </tr>
      `;
        }
    });

    html += `</tbody></table>`;
    document.getElementById("contentWrap").innerHTML = html;
}

// 🔹 تبدیل وضعیت به فارسی
function translateStatus(status) {
    if (!status) return "نامشخص";
    switch (status.toLowerCase()) {
        case "approve":
        case "approved":
            return "تأیید شده";
        case "reject":
        case "rejected":
            return "رد شده";
        case "pending":
            return "در انتظار بررسی";
        default:
            return status;
    }
}

// 🔹 تأیید فیش و افزودن روزها
async function approveReceipt(id) {
    const jwtToken = getJwt();
    const days = parseInt(document.getElementById("days_" + id).value || "0");

    const res = await fetch("/api/admin/receipts/approve", {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Authorization": "Bearer " + jwtToken
        },
        body: JSON.stringify({ Id: id, Days: days })
    });

    if (res.ok) {
        alert("✅ اشتراک تمدید و فیش تأیید شد");
        loadReceipts();
    } else {
        const err = await res.text();
        alert("❌ خطا: " + err);
    }
}

// 🔹 رد فیش
async function rejectReceipt(id) {
    const jwtToken = getJwt();

    const res = await fetch("/api/admin/receipts/reject", {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Authorization": "Bearer " + jwtToken
        },
        body: JSON.stringify({ Id: id })
    });

    if (res.ok) {
        alert("🚫 فیش رد شد");
        loadReceipts();
    } else {
        const err = await res.text();
        alert("❌ خطا: " + err);
    }
}
