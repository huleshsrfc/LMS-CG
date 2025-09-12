function hasPermission(moduleName, subModuleName = null, requireWrite = false) {
    if (!window.userPermissions) return false;

    let perm = subModuleName
        ? window.userPermissions.find(p => p.moduleName === moduleName && p.subModuleName === subModuleName)
        : window.userPermissions.find(p => p.moduleName === moduleName);

    if (!perm) return false;

    return requireWrite ? perm.canWrite : (perm.canRead || perm.canWrite);
}

// function hasPermission(moduleName, subModuleName = null, requireWrite = false) {
//     if (!window.userPermissions) return false;

//     // normalize subModuleName (treat undefined as null)
//     if (subModuleName === undefined) subModuleName = null;

//     let perm = window.userPermissions.find(p => 
//         p.moduleName === moduleName && 
//         (p.subModuleName || null) === subModuleName
//     );

//     if (!perm) return false;

//     return requireWrite ? perm.canWrite : (perm.canRead || perm.canWrite);
// }

function hasPermission(moduleName, subModuleName = null, requireWrite = false) {
    if (!window.userPermissions) return false;

    // Normalize undefined / empty string
    if (subModuleName === undefined || subModuleName === "" || subModuleName === "null")
        subModuleName = null;

    let perm = window.userPermissions.find(p =>
        p.moduleName === moduleName &&
        ((p.subModuleName ?? null) === subModuleName)
    );

    if (!perm) return false;

    return requireWrite ? perm.canWrite : (perm.canRead || perm.canWrite);
}



function applyMenuPermissions() {
    document.querySelectorAll("[requires-permission-module]").forEach(el => {
        const moduleName = el.getAttribute("requires-permission-module");
        const subName = el.getAttribute("requires-permission-sub");
        const requireWrite = el.getAttribute("requires-permission-write") === "true";

        if (!hasPermission(moduleName, subName, requireWrite)) {
            el.parentElement.style.display = "none";
        }
    });

    // Hide parent menu if all children are hidden
    document.querySelectorAll(".has-arrow").forEach(parent => {
        const childLis = parent.nextElementSibling?.querySelectorAll("li");
        if (childLis && Array.from(childLis).every(li => li.style.display === "none")) {
            parent.parentElement.style.display = "none";
        }
    });
}

document.addEventListener("DOMContentLoaded", applyMenuPermissions);
