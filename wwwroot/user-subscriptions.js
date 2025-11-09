// user-subscriptions.js

async function loadSubscriptionHistory() {
    const wrap = document.getElementById("contentWrap") || document.body;

    try {
        const res = await fetch("/api/subscription/history", {
            headers: { "Authorization": "Bearer " + localStorage.getItem("jwt") }
        });

        if (!res.ok) {
            wrap.innerHTML = `<p style="color:red">❌ خطا در دریافت تاریخچه</p>`;
            return;
        }

        const data = await res.json();

        let html = `
        <h2>📜 تاریخچه اشتراک‌ها</h2>
        <table class="table" style="width:100%; border-collapse:collapse; margin-top:12px">
            <thead>
                <tr>
                    <th style="border:1px solid #ccc; padding:8px">نوع اشتراک</th>
                    <th style="border:1px solid #ccc; padding:8px">تاریخ شروع</th>
                    <th style="border:1px solid #ccc; padding:8px">تاریخ پایان</th>
                    <th style="border:1px solid #ccc; padding:8px">روزها</th>
                    <th style="border:1px solid #ccc; padding:8px">وضعیت</th>
                    <th style="border:1px solid #ccc; padding:8px">روز باقی‌مانده</th>
                </tr>
            </thead>
            <tbody>
        `;

        if (!data || data.length === 0) {
            html += `<tr><td colspan="6" style="padding:12px; text-align:center">هیچ اشتراکی یافت نشد</td></tr>`;
        } else {
            data.forEach(h => {
                const startDate = new Date(h.startDate || h.start);
                const endDate = new Date(h.endDate || h.end);

                const startStr = !isNaN(startDate) ? startDate.toLocaleDateString("fa-IR", { day: "numeric", month: "long", year: "numeric" }) : "-";
                const endStr = !isNaN(endDate) ? endDate.toLocaleDateString("fa-IR", { day: "numeric", month: "long", year: "numeric" }) : "-";

                const now = new Date();
                const active = endDate >= now;
                const daysLeft = active ? Math.ceil((endDate - now) / (1000 * 60 * 60 * 24)) : 0;

                html += `
                <tr>
                    <td style="border:1px solid #ccc; padding:8px">${h.type}</td>
                    <td style="border:1px solid #ccc; padding:8px">${startStr}</td>
                    <td style="border:1px solid #ccc; padding:8px">${endStr}</td>
                    <td style="border:1px solid #ccc; padding:8px">${h.days ?? "-"}</td>
                    <td style="border:1px solid #ccc; padding:8px; color:${active ? "green" : "red"}">
                        ${active ? "✅ فعال" : "❌ منقضی"}
                    </td>
                    <td style="border:1px solid #ccc; padding:8px">${active ? daysLeft + " روز" : "-"}</td>
                </tr>
                `;
            });
        }

        html += `</tbody></table>`;
        wrap.innerHTML = html;

    } catch (err) {
        console.error("Subscription history error:", err);
        wrap.innerHTML = `<p style="color:red">❌ خطای ارتباط با سرور</p>`;
    }
}

// اجرای اولیه
loadSubscriptionHistory();
