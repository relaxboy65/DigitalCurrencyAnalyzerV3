// admin-usersdelete.js
let deleteTargetId = null;

function openDeleteModal(id) {
    deleteTargetId = id;
    document.getElementById("deleteModal").style.display = "flex"; // 👈 flex برای وسط‌چین
}

function closeDeleteModal() {
    deleteTargetId = null;
    document.getElementById("deleteModal").style.display = "none";
}

async function confirmDelete() {
    if (!deleteTargetId) return;
    await fetch("/admin/users/" + deleteTargetId, {
        method: "DELETE",
        headers: { "Authorization": "Bearer " + jwtToken }
    });
    closeDeleteModal();
    loadUsers("manage"); // بعد از حذف، لیست دوباره لود شود
}
