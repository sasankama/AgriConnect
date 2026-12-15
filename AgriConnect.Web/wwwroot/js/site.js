document.addEventListener("click", (event) => {
    const link = event.target.closest(".dashboard-nav-link, .workspace-module-card, .table-actions a");
    if (!link || event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
        return;
    }

    const content = document.querySelector(".dashboard-content");
    const loadingIndicator = content?.querySelector(".dashboard-loading-indicator");
    if (content && loadingIndicator) {
        content.setAttribute("aria-busy", "true");
        loadingIndicator.hidden = false;
    }
});

document.addEventListener("submit", (event) => {
    const form = event.target.closest("form[data-confirm]");
    if (form && !window.confirm(form.dataset.confirm)) {
        event.preventDefault();
    }
});
