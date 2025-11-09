// ======== common.js ========

// گرفتن توکن JWT از localStorage
let jwtToken = localStorage.getItem("jwt");

// اگر کاربر لاگین نکرده بود → برگرده به صفحه ورود
if (!jwtToken) {
    window.location.href = "/login.html";
}

// وقتی صفحه آماده شد
document.addEventListener("DOMContentLoaded", () => {
    loadProfileFromServer();
    updateClock();
    setInterval(updateClock, 1000);
});

// گرفتن پروفایل از سرور
async function loadProfileFromServer() {
    try {
        const res = await fetch("/user/profile", {
            headers: { "Authorization": "Bearer " + jwtToken }
        });
        console.log("Profile status:", res.status);

        if (res.ok) {
            const data = await res.json();
            console.log("Profile data:", data);

            // ذخیره در localStorage (اختیاری)
            localStorage.setItem("username", data.username);
            localStorage.setItem("fullName", data.fullName);

            // نمایش نام کاربر در هدر
            const userInfoEl = document.getElementById("userInfo");
            if (userInfoEl) {
                userInfoEl.innerText = "👤 " + (data.fullName || data.username);
            }

            // نمایش وضعیت اشتراک در هدر
            showSubscription(data.subscriptionType, data.subscriptionEnd);

        } else {
            console.warn("Profile fetch failed:", await res.text());
            // اگر توکن نامعتبر بود → پاک و ریدایرکت
            localStorage.removeItem("jwt");
            window.location.href = "/login.html";
        }
    } catch (err) {
        console.error("Profile load error:", err);
        localStorage.removeItem("jwt");
        window.location.href = "/login.html";
    }
}

// تابع نمایش اطلاعات اشتراک
function showSubscription(subType, subEnd) {
    const subEl = document.getElementById("subscriptionInfo");
    if (!subEl) return;

    if (!subEnd) {
        subEl.innerText = "📅 اشتراک فعال نیست";
        return;
    }

    const end = new Date(subEnd);
    const now = new Date();
    const diff = Math.ceil((end - now) / (1000 * 60 * 60 * 24));

    let typeFa = "";
    switch (subType?.toLowerCase()) {
        case "free": typeFa = "رایگان"; break;
        case "premium": typeFa = "پریمیوم"; break;
        case "basic": typeFa = "پایه"; break;
        default: typeFa = subType || "نامشخص";
    }

    const daysLeft = diff > 0 ? diff + " روز" : "منقضی شده";
    const endFa = end.toLocaleDateString("fa-IR", {
        year: "numeric",
        month: "numeric",
        day: "numeric"
    });

    subEl.innerText = `📅 نوع اشتراک: ${typeFa} | روز باقی‌مانده: ${daysLeft} | پایان: ${endFa}`;
}

// ساعت و تاریخ زنده
function updateClock() {
    const now = new Date();
    const parts = new Intl.DateTimeFormat("fa-IR", {
        weekday: "long", year: "numeric", month: "long", day: "numeric"
    }).formatToParts(now);

    const weekday = parts.find(p => p.type === "weekday")?.value || "";
    const day = parts.find(p => p.type === "day")?.value || "";
    const month = parts.find(p => p.type === "month")?.value || "";
    const year = parts.find(p => p.type === "year")?.value || "";

    const dateFa = `${weekday} ${day} ${month} ${year}`;
    const timeFa = now.toLocaleTimeString("fa-IR", {
        hour: "2-digit", minute: "2-digit", second: "2-digit"
    });

    const el = document.getElementById("clock");
    if (el) el.innerText = `${dateFa} | ${timeFa}`;
}

// خروج از سیستم
function logout() {
    localStorage.clear();
    window.location.href = "/login.html";
}
