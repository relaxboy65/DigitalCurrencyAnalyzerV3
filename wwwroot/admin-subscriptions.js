// admin-subscriptions.js

function getJwt() {
    return localStorage.getItem("jwt");
}

async function loadSubscriptions() {
    const jwtToken = getJwt();
    if (!jwtToken) {
        alert("توکن یافت نشد، لطفاً دوباره وارد شوید");
        window.location.href = "/login.html";
        return;
    }

    const res = await fetch("/api/admin/subscriptions", {
        headers: { "Authorization": "Bearer " + jwtToken }
    });

    if (!res.ok) {
        document.getElementById("contentWrap").innerHTML =
            `<p style="color:red">خطا در دریافت اشتراک‌ها</p>`;
        return;
    }

    const subs = await res.json();

    let html = `
    <h2>مدیریت اشتراک‌ها</h2>
    <table>
      <thead>
        <tr>
          <th>شناسه</th>
          <th>کاربر</th>
          <th>نوع</th>
          <th>تاریخ شروع</th>
          <th>تاریخ پایان</th>
          <th>روزها</th>
          <th>منبع ایجاد</th>
          <th>تاریخ ثبت</th>
          <th>فیش مرتبط</th>
        </tr>
      </thead>
      <tbody>
    `;

    subs.forEach(s => {
        html += `
          <tr>
            <td>${s.id}</td>
            <td>${s.username}</td>
            <td>${s.type}</td>
            <td>${toPersianDate(s.startDate)}</td>
            <td>${toPersianDate(s.endDate)}</td>
            <td>${s.days}</td>
            <td class="${s.source === 'receipt' ? 'source-receipt' : 'source-admin'}">
              ${s.source === 'receipt' ? 'ثبت فیش' : 'ویرایش ادمین'}
            </td>
            <td>${toPersianDateTime(s.createdAt)}</td>
            <td>${s.receiptId ? 'فیش #' + s.receiptId : '-'}</td>
          </tr>
        `;
    });

    html += `</tbody></table>`;
    document.getElementById("contentWrap").innerHTML = html;
}

function toPersianDate(dateStr) {
    if (!dateStr) return "-";
    return new Date(dateStr).toLocaleDateString('fa-IR', {
        year: 'numeric',
        month: 'long',
        day: 'numeric',
        calendar: 'persian'
    });
}

function toPersianDateTime(dateStr) {
    if (!dateStr) return "-";
    return new Date(dateStr).toLocaleString('fa-IR', {
        year: 'numeric',
        month: 'long',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
        calendar: 'persian'
    });
}

// اجرای اولیه
loadSubscriptions();
