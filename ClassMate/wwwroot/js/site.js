// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

const dashboardLoadStatus = document.getElementById("dashboard-load-status");

document.querySelectorAll("[data-course-scope]").forEach(form => {
    const institution = form.querySelector("[data-course-institution]");
    const semester = form.querySelector("[data-course-semester]");
    if (!institution || !semester) return;

    const updateSemesters = () => {
        semester.querySelectorAll("[data-institution]").forEach(option => {
            option.hidden = !!institution.value && option.dataset.institution !== institution.value;
            option.disabled = option.hidden;
        });
        if (semester.selectedOptions[0]?.disabled) semester.value = "";
    };

    institution.addEventListener("change", updateSemesters);
    updateSemesters();
});

if (dashboardLoadStatus) {
    document.querySelectorAll('[data-dashboard-link="true"]').forEach(link => {
        link.addEventListener("click", event => {
            if (!event.defaultPrevented && event.button === 0 &&
                !event.metaKey && !event.ctrlKey && !event.shiftKey && !event.altKey) {
                dashboardLoadStatus.textContent = "Loading dashboard…";
            }
        });
    });

    window.addEventListener("pageshow", () => {
        dashboardLoadStatus.textContent = "";
    });
}
