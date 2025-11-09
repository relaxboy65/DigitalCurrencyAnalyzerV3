let deleteSymbolTargetId = null;

// ======== لیست نمادها ========
async function loadSymbols(mode = "view") {
    clearContent();
    const res = await fetch("/admin/symbols", {
        headers: { "Authorization": "Bearer " + jwtToken }
    });
    const data = await res.json();
    renderSymbols(data, mode);
}

function renderSymbols(data, mode = "view") {
    let html = `
    <div class="table-box">
      <h3>${mode === "manage" ? "مدیریت ارزها" : "لیست ارزها"}</h3>
      <table>
        <thead>
          <tr>
            <th>SymbolCode</th>
            <th>DisplayName</th>
            <th>IsActive</th>
            ${mode === "manage" ? "<th>عملیات</th>" : ""}
          </tr>
        </thead>
        <tbody>
  `;

    data.forEach(s => {
        html += `
      <tr>
        <td>${s.symbolCode}</td>
        <td>${s.displayName}</td>
        <td>${s.isActive ? "✅" : "❌"}</td>
        ${mode === "manage" ? `
          <td>
            <button class="btn-delete" onclick="openDeleteSymbolModal(${s.id})">🗑️ حذف</button>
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

// ======== افزودن نماد ========
function showAddSymbolForm() {
    clearContent();
    document.getElementById("contentWrap").innerHTML = `
    <div class="form-box">
      <h3>افزودن نماد</h3>
      <div class="form-group">
        <label>SymbolCode <span class="required">*</span></label>
        <input id="sCode" placeholder="SymbolCode" required>
      </div>
      <div class="form-group">
        <label>DisplayName <span class="required">*</span></label>
        <input id="sName" placeholder="DisplayName" required>
      </div>
      <div class="form-group">
        <label><input type="checkbox" id="sIsActive" checked> فعال</label>
      </div>
      <button class="btn-add" onclick="addSymbol()">ثبت</button>
      <button class="btn-cancel" onclick="loadSymbols('manage')">انصراف</button>
    </div>`;
}

async function addSymbol() {
    const symbol = {
        symbolCode: document.getElementById("sCode").value,
        displayName: document.getElementById("sName").value,
        isActive: document.getElementById("sIsActive").checked
    };
    await fetch("/admin/symbols", {
        method: "POST",
        headers: { "Content-Type": "application/json", "Authorization": "Bearer " + jwtToken },
        body: JSON.stringify(symbol)
    });
    loadSymbols("manage");
}

// ======== حذف نماد با مودال ========
function openDeleteSymbolModal(id) {
    deleteSymbolTargetId = id;
    document.getElementById("deleteModal").style.display = "flex";
    // متن مودال را تغییر بدهیم تا مشخص شود برای ارز است
    document.querySelector("#deleteModal .modal-content p").innerText =
        "آیا مطمئن هستید که می‌خواهید این نماد را حذف کنید؟";
    // دکمه تأیید را به deleteSymbol وصل کنیم
    document.querySelector("#deleteModal .btn-delete").setAttribute("onclick", "confirmDeleteSymbol()");
}

async function confirmDeleteSymbol() {
    if (!deleteSymbolTargetId) return;
    await fetch("/admin/symbols/" + deleteSymbolTargetId, {
        method: "DELETE",
        headers: { "Authorization": "Bearer " + jwtToken }
    });
    closeDeleteModal();
    loadSymbols("manage");
}
