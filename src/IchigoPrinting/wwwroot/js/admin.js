// Admin list filters: submit as soon as a select changes, so the separate filter button is only needed without JavaScript.
document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll("form[data-auto-filter]").forEach((form) => {
        form.classList.add("is-auto");
        form.querySelectorAll("select").forEach((select) => {
            select.addEventListener("change", () => form.requestSubmit());
        });
    });
});
