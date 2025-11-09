const $ = (id) => document.getElementById(id);

async function registerUser(ev) {
    ev.preventDefault();

    const dto = {
        firstName: $("firstName").value.trim(),
        lastName: $("lastName").value.trim(),
        email: $("email").value.trim(),
        mobile: $("mobile").value.trim(),
        username: $("username").value.trim(),
        password: $("password").value
    };

    // بررسی رمز عبور
    const passwordRegex = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$/;
    if (!passwordRegex.test(dto.password)) {
        $("err-password").textContent = "رمز عبور باید حداقل ۸ کاراکتر، شامل حروف بزرگ، کوچک و عدد باشد";
        $("err-password").style.display = "block";
        return; // ❌ ادامه نده
    }


    // 🔹 مرحله اول: بررسی یکتا بودن
    try {
        const checkRes = await fetch("/api/users/check", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                email: dto.email,
                mobile: dto.mobile,
                username: dto.username
            })
        });

        const checkData = await checkRes.json();

        if (!checkData.ok) {
            // نمایش خطاها
            if (checkData.emailExists) {
                $("err-email").textContent = "این ایمیل قبلاً ثبت شده است";
                $("err-email").style.display = "block";
            }
            if (checkData.mobileExists) {
                $("err-mobile").textContent = "این شماره موبایل قبلاً ثبت شده است";
                $("err-mobile").style.display = "block";
            }
            if (checkData.usernameExists) {
                $("err-username").textContent = "این نام کاربری قبلاً ثبت شده است";
                $("err-username").style.display = "block";
            }
            return; // ❌ ادامه نده
        }
    } catch (err) {
        console.error("Check error:", err);
        $("formMsg").textContent = "❌ خطا در بررسی یکتا بودن";
        $("formMsg").className = "msg error";
        return;
    }

    // 🔹 مرحله دوم: ثبت‌نام واقعی
    try {
        const res = await fetch("/api/register", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(dto)
        });

        const data = await res.json();

        if (res.ok) {
            $("formMsg").textContent = data.message;
            $("formMsg").className = "msg success";

            // نمایش QR و کد دستی
            $("qrImage").src = data.qrCodeUrl;
            $("qrImage").style.display = "block";
            $("manualCode").textContent = data.secret;
            $("qrSection").style.display = "block";
            $("verify2fa-section").style.display = "block";
        } else {
            $("formMsg").textContent = data.message || "ثبت‌نام ناموفق بود";
            $("formMsg").className = "msg error";
        }
    } catch (err) {
        console.error("Signup error:", err);
        $("formMsg").textContent = "❌ خطا در ارتباط با سرور";
        $("formMsg").className = "msg error";
    }
}


async function verify2FA() {
    const username = $("username").value.trim();
    const code = $("otp").value.trim();

    try {
        const res = await fetch("/api/register/verify-2fa", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ username, code })
        });

        const data = await res.json();

        if (res.ok) {
            $("formMsg").textContent = data.message;
            $("formMsg").className = "msg success";
            setTimeout(() => { window.location.href = "/login.html"; }, 1500);
        } else {
            $("formMsg").textContent = data.message || "❌ کد نادرست است";
            $("formMsg").className = "msg error";
        }
    } catch (err) {
        console.error("Verify error:", err);
        $("formMsg").textContent = "❌ خطا در ارتباط با سرور";
        $("formMsg").className = "msg error";
    }
}

window.registerUser = registerUser;
window.verify2FA = verify2FA;
