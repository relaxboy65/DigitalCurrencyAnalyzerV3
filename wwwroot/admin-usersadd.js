// ======== admin-usersadd.js ========

// نمایش فرم ایجاد کاربر
function showAddUserForm() {
    clearContent();
    document.getElementById("contentWrap").innerHTML = `
      <div class="form-group">
        <label>Email <span class="required">*</span></label>
        <input id="uEmail" type="email" placeholder="Email" required>
      </div>

      <div class="form-group">
        <label>FirstName <span class="required">*</span></label>
        <input id="uFirstName" placeholder="FirstName" required>
      </div>

      <div class="form-group">
        <label>LastName <span class="required">*</span></label>
        <input id="uLastName" placeholder="LastName" required>
      </div>

      <div class="form-group">
        <label>Mobile <span class="required">*</span></label>
        <input id="uMobile" placeholder="Mobile" required>
      </div>

      <div class="form-group">
        <label>Password <span class="required">*</span></label>
        <input id="uPassword" type="password" placeholder="Password" required>
        <small class="hint">رمز عبور باید حداقل ۸ کاراکتر و شامل عدد، حروف بزرگ و کوچک انگلیسی باشد</small>
      </div>

      <div class="form-group">
        <label>Role <span class="required">*</span></label>
        <select id="uRole" onchange="toggleRoleSubscription()" required>
          <option>User</option>
          <option>Admin</option>
        </select>
      </div>

      <div class="form-group">
        <label>SubscriptionType <span class="required">*</span></label>
        <select id="uSubscriptionType" onchange="toggleSubscriptionInput()" required>
          <option value="Free">Free</option>
          <option value="Premium">Premium</option>
        </select>
      </div>

      <div id="subscriptionLengthBox" class="form-group" style="display:none;">
        <label>مدت اشتراک (روز) <span class="required">*</span></label>
        <input type="number" id="uSubscriptionLength" placeholder="مدت اشتراک (روز)">
      </div>

      <button class="btn-add" onclick="addUser()">ثبت</button>
    </div>`;
    toggleSubscriptionInput();
}

// تغییر گزینه‌های اشتراک بر اساس نقش
function toggleRoleSubscription() {
    const role = document.getElementById("uRole").value;
    const subSelect = document.getElementById("uSubscriptionType");
    if (role === "Admin") {
        subSelect.innerHTML = `<option value="Premium">Premium</option>`;
    } else {
        subSelect.innerHTML = `<option value="Free">Free</option><option value="Premium">Premium</option>`;
    }
    toggleSubscriptionInput();
}

// نمایش/مخفی‌سازی طول اشتراک
function toggleSubscriptionInput() {
    const type = document.getElementById("uSubscriptionType").value;
    const lengthBox = document.getElementById("subscriptionLengthBox");
    lengthBox.style.display = (type === "Premium") ? "block" : "none";
}

// اعتبارسنجی فرم
function validateUserForm(user) {
    const usernameRegex = /^[A-Za-z0-9]+$/;
    const passwordRegex = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d).{8,}$/;

    if (!usernameRegex.test(user.username)) {
        alert("❌ نام کاربری فقط باید شامل حروف انگلیسی و عدد باشد");
        return false;
    }
    if (!passwordRegex.test(user.password)) {
        alert("❌ رمز عبور باید حداقل ۸ کاراکتر و شامل عدد، حروف بزرگ و کوچک انگلیسی باشد");
        return false;
    }
    return true;
}

// افزودن کاربر
async function addUser() {
    const type = document.getElementById("uSubscriptionType").value;
    const today = new Date();
    let start = today.toISOString().split('T')[0];
    let end = "";

    if (type === "Free") {
        const tomorrow = new Date();
        tomorrow.setDate(today.getDate() + 1);
        end = tomorrow.toISOString().split('T')[0];
    } else {
        const days = parseInt(document.getElementById("uSubscriptionLength").value || "0");
        const endDate = new Date();
        endDate.setDate(today.getDate() + days);
        end = endDate.toISOString().split('T')[0];
    }

    const user = {
        username: document.getElementById("uUsername").value.trim(),
        email: document.getElementById("uEmail").value.trim(),
        firstName: document.getElementById("uFirstName").value.trim(),
        lastName: document.getElementById("uLastName").value.trim(),
        mobile: document.getElementById("uMobile").value.trim(),
        password: document.getElementById("uPassword").value,
        role: document.getElementById("uRole").value,
        isActive: true,
        subscriptionType: type,
        subscriptionStart: start,
        subscriptionEnd: end
    };

    if (!validateUserForm(user)) return;

    try {
        const res = await fetch("/admin/users", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "Authorization": "Bearer " + localStorage.getItem("jwt")
            },
            body: JSON.stringify(user)
        });

        if (res.ok) {
            alert("✅ کاربر با موفقیت اضافه شد");
            loadUsers("manage");
        } else {
            alert("❌ خطا در افزودن کاربر");
        }
    } catch (err) {
        console.error("Add user error:", err);
        alert("❌ خطا در ارتباط با سرور");
    }
}
