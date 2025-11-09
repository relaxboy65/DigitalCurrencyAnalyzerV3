// admin-userslist.js


// پاک کردن محتوای مرکزی
function clearContent() {
    document.getElementById("contentWrap").innerHTML = "";
}

// ======== لیست / مدیریت کاربران ========
async function loadUsers(mode = "view") {
    clearContent();
    const res = await fetch("/admin/users", {
        headers: { "Authorization": "Bearer " + jwtToken }
    });
    const data = await res.json();
    renderUsers(data, mode);
}

function renderUsers(data, mode = "view") {
    let html = `
    <div class="table-box">
      <h3>${mode === "manage" ? "مدیریت کاربران" : "لیست کاربران"}</h3>
      <table>
        <thead>
          <tr>
            <th>Username</th>
            <th>Email</th>
            <th>Role</th>
            <th>SubscriptionType</th>
            <th>DaysLeft</th>
            ${mode === "manage" ? "<th>عملیات</th>" : ""}
          </tr>
        </thead>
        <tbody>
  `;

    data.forEach(u => {
        let daysLeft = "";
        if (u.subscriptionEnd) {
            const end = new Date(u.subscriptionEnd);
            const now = new Date();
            const diff = Math.ceil((end - now) / (1000 * 60 * 60 * 24));
            daysLeft = diff > 0 ? diff + " روز" : "منقضی";
        }

        html += `
      <tr>
        <td>${u.username}</td>
        <td>${u.email}</td>
        <td>${u.role}</td>
        <td>${u.subscriptionType ?? ""}</td>
        <td>${daysLeft}</td>
        ${mode === "manage" ? `
          <td>
            <button class="btn-edit" onclick="showEditUserForm(${u.id})">✏️ ویرایش</button>
            <button class="btn-delete" onclick="openDeleteModal(${u.id})">🗑️ حذف</button>
          </td>` : ""}
      </tr>
    `;
    });

    html += `
        </tbody>
      </table>
    </div>
  `;

    document.getElementById("contentWrap").innerHTML = html;
}
