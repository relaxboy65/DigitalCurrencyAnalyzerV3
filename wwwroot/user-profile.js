// user-profile.js

const jwt = localStorage.getItem("jwt");
const authHeader = { "Authorization": "Bearer " + jwt };

function setMsg(el, text, type) {
    if (!el) return;
    el.textContent = text;
    el.className = "msg " + (type || "");
}

async function loadUserProfile() {
    const wrap = document.getElementById("contentWrap") || document.body;

    // اگر فرم قبلاً ساخته نشده، اسکلت HTML رو بساز
    if (!document.getElementById("profileForm")) {
        wrap.innerHTML = `
        <div class="box">
            <h2>پروفایل کاربر</h2>
            <div id="subscriptionBox" class="msg info" style="margin-bottom: 16px;">
                <span id="subscriptionText">در حال بارگذاری وضعیت اشتراک...</span>
            </div>

            <form id="profileForm" class="form">
                <div class="form-row">
                    <div class="form-group">
                        <label>نام کاربری</label>
                        <input id="username" class="input" disabled>
                    </div>
                    <div class="form-group">
                        <label>ایمیل</label>
                        <input id="email" type="email" class="input" required>
                    </div>
                </div>

                <div class="form-row">
                    <div class="form-group">
                        <label>نام</label>
                        <input id="firstName" class="input" required>
                    </div>
                    <div class="form-group">
                        <label>نام خانوادگی</label>
                        <input id="lastName" class="input" required>
                    </div>
                </div>

                <div class="form-row">
                    <div class="form-group">
                        <label>موبایل</label>
                        <input id="mobile" class="input" inputmode="tel" pattern="[0-9+ -]{6,}" title="شماره معتبر وارد کنید" required>
                    </div>
                </div>

                <div class="form-actions">
                    <button type="submit" class="btn-add">ذخیره تغییرات</button>
                </div>
            </form>

            <div id="profileMsg" class="msg" aria-live="polite"></div>
        </div>
        `;

        // فقط یک بار لیسنر ثبت می‌کنیم
        const form = document.getElementById("profileForm");
        form.addEventListener("submit", async (e) => {
            e.preventDefault();
            const msg = document.getElementById("profileMsg");

            const body = {
                firstName: document.getElementById("firstName").value.trim(),
                lastName: document.getElementById("lastName").value.trim(),
                email: document.getElementById("email").value.trim(),
                mobile: document.getElementById("mobile").value.trim()
            };

            if (!body.firstName || !body.lastName || !body.email || !body.mobile) {
                setMsg(msg, "⚠️ لطفاً همه فیلدها را کامل کنید", "warning");
                return;
            }

            try {
                const res = await fetch("/user/profile", {
                    method: "PUT",
                    headers: { "Content-Type": "application/json", ...authHeader },
                    body: JSON.stringify(body)
                });

                if (res.ok) {
                    setMsg(msg, "✅ پروفایل بروزرسانی شد", "success");
                    await refreshProfileFields();
                } else {
                    let serverMsg = "❌ خطا در بروزرسانی پروفایل";
                    try {
                        const err = await res.json();
                        if (err?.message) serverMsg = "❌ " + err.message;
                    } catch { }
                    setMsg(msg, serverMsg, "error");
                }
            } catch (err) {
                console.error("Profile update error:", err);
                setMsg(msg, "❌ خطای ارتباط با سرور", "error");
            }
        });
    }

    // بارگذاری داده‌ها
    await refreshProfileFields();
}

// فقط فیلدها را تازه می‌کند
async function refreshProfileFields() {
    const msg = document.getElementById("profileMsg");
    try {
        const res = await fetch("/user/profile", { headers: authHeader });
        if (!res.ok) {
            setMsg(msg, "❌ خطا در دریافت پروفایل", "error");
            return;
        }
        const data = await res.json();

        const usernameEl = document.getElementById("username");
        if (usernameEl) usernameEl.value = data.username ?? "";

        const firstNameEl = document.getElementById("firstName");
        if (firstNameEl) firstNameEl.value = data.firstName ?? "";

        const lastNameEl = document.getElementById("lastName");
        if (lastNameEl) lastNameEl.value = data.lastName ?? "";

        const emailEl = document.getElementById("email");
        if (emailEl) emailEl.value = data.email ?? "";

        const mobileEl = document.getElementById("mobile");
        if (mobileEl) mobileEl.value = data.mobile ?? "";

        await loadSubscriptionStatus();
    } catch (err) {
        console.error("Profile load error:", err);
        setMsg(msg, "❌ خطای ارتباط با سرور", "error");
    }
}


async function loadSubscriptionStatus() {
    try {
        const res = await fetch("/api/subscription/status", { headers: authHeader });
        if (!res.ok) {
            const box = document.getElementById("subscriptionBox");
            const text = document.getElementById("subscriptionText");
            if (box && text) {
                box.className = "msg warning";
                text.textContent = "❌ عدم دریافت وضعیت اشتراک";
            }
            return;
        }

        const s = await res.json();
        // 🔹 استفاده از تابع مشترک در common.js
        showSubscription(s.type, s.end);

        // همچنین نمایش در فرم پروفایل
        const box = document.getElementById("subscriptionBox");
        const text = document.getElementById("subscriptionText");
        if (box && text) {
            if (s.active) {
                box.className = "msg success";
                text.textContent = `اشتراک فعال: نوع ${s.type || "نامشخص"} | پایان: ${s.end ? new Date(s.end).toLocaleString("fa-IR") : "-"}`;
            } else {
                box.className = "msg error";
                text.textContent = `اشتراک غیرفعال: نوع ${s.type || "None"} | پایان: ${s.end ? new Date(s.end).toLocaleString("fa-IR") : "-"}`;
            }
        }
    } catch (err) {
        console.error("Subscription load error:", err);
        const box = document.getElementById("subscriptionBox");
        const text = document.getElementById("subscriptionText");
        if (box && text) {
            box.className = "msg warning";
            text.textContent = "❌ خطا در دریافت وضعیت اشتراک";
        }
    }
}





// اجرای اولیه
loadUserProfile();
