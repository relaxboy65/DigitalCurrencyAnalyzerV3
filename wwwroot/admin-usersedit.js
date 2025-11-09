// admin-usersedit.js

// پاک کردن محتوای مرکزی
function clearContent() {
    document.getElementById("contentWrap").innerHTML = "";
}

// نمایش فرم ویرایش کاربر
async function showEditUserForm(id) {
    clearContent();
    const res = await fetch("/admin/users/" + id, {
        headers: { "Authorization": "Bearer " + jwtToken }
    });
    const u = await res.json();

    // پیدا کردن بزرگ‌ترین تاریخ پایان
    let latestSub = null;
    if (u.subscriptions && u.subscriptions.length > 0) {
        latestSub = u.subscriptions.reduce((max, s) => {
            return new Date(s.endDate) > new Date(max.endDate) ? s : max;
        });
    }

    let daysLeft = 0;
    let subType = "ندارد";
    if (latestSub) {
        subType = latestSub.type;
        const end = new Date(latestSub.endDate);
        const now = new Date();
        const diff = Math.ceil((end - now) / (1000 * 60 * 60 * 24));
        daysLeft = diff > 0 ? diff : 0;
    }

    document.getElementById("contentWrap").innerHTML = `
    <div class="form-box">
      <h3>ویرایش کاربر</h3>

      <div class="form-group">
        <label>Email <span class="required">*</span></label>
        <input id="uEmail" value="${u.email}">
      </div>

      <div class="form-group">
        <label>FirstName <span class="required">*</span></label>
        <input id="uFirstName" value="${u.firstName}">
      </div>

      <div class="form-group">
        <label>LastName <span class="required">*</span></label>
        <input id="uLastName" value="${u.lastName}">
      </div>

      <div class="form-group">
        <label>Mobile <span class="required">*</span></label>
        <input id="uMobile" value="${u.mobile}">
      </div>

      <div class="form-group">
        <label>Role <span class="required">*</span></label>
        <select id="uRole">
          <option ${u.role === "User" ? "selected" : ""}>User</option>
          <option ${u.role === "Admin" ? "selected" : ""}>Admin</option>
        </select>
      </div>

      <p>اشتراک فعلی: ${subType} | روزهای باقی‌مانده: ${daysLeft}</p>

      <div class="form-group">
        <label>روزهای اضافه شونده</label>
        <input type="number" id="uDaysToAdd" value="0">
      </div>

      <button class="btn-add" onclick="editUser(${u.id})">ذخیره</button>
      <button class="btn-cancel" onclick="cancelEdit()">انصراف</button>
    </div>`;
}

function cancelEdit() {
    loadUsers("manage"); // بازگشت به لیست کاربران
}

// ذخیره تغییرات کاربر + افزودن روز به اشتراک
async function editUser(id) {
    const daysToAdd = parseInt(document.getElementById("uDaysToAdd").value || "0");

    // گرفتن اطلاعات کاربر
    const res = await fetch("/admin/users/" + id, {
        headers: { "Authorization": "Bearer " + jwtToken }
    });
    const u = await res.json();

    // پیدا کردن بزرگ‌ترین تاریخ پایان
    let latestSub = null;
    if (u.subscriptions && u.subscriptions.length > 0) {
        latestSub = u.subscriptions.reduce((max, s) => {
            return new Date(s.endDate) > new Date(max.endDate) ? s : max;
        });
    }

    let startDate, endDate;
    const now = new Date();

    if (latestSub && new Date(latestSub.endDate) >= now) {
        // اشتراک فعال → تمدید روی همان
        startDate = new Date(latestSub.endDate);
    } else {
        // اشتراک منقضی یا وجود ندارد → از امروز شروع شود
        startDate = now;
    }

    endDate = new Date(startDate);
    endDate.setDate(endDate.getDate() + daysToAdd);

    const subscription = {
        type: "Premium",
        startDate: startDate.toISOString(),
        endDate: endDate.toISOString(),
        days: daysToAdd,
        createdAt: new Date().toISOString(),
        source: "admin",
        receiptId: null
    };


    // ایجاد رکورد جدید در جدول Subscriptions
    await fetch(`/admin/users/${id}/subscriptions`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Authorization": "Bearer " + jwtToken
        },
        body: JSON.stringify(subscription)
    });

    loadUsers("manage");
}