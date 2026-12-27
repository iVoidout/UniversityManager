(() => {
    const dialog = document.getElementById("appConfirmDialog");
    if (!dialog) return;
    const message = document.getElementById("appConfirmMessage");
    const title = document.getElementById("appConfirmTitle");
    let pendingForm = null;

    const close = accepted => {
        if (dialog.open) dialog.close(accepted ? "accept" : "cancel");
    };
    document.getElementById("appConfirmCancel").addEventListener("click", () => close(false));
    document.getElementById("appConfirmClose").addEventListener("click", () => close(false));
    document.getElementById("appConfirmAccept").addEventListener("click", () => close(true));
    dialog.addEventListener("close", () => {
        const form = pendingForm;
        pendingForm = null;
        if (dialog.returnValue === "accept" && form) {
            form.dataset.confirmed = "true";
            form.requestSubmit();
            delete form.dataset.confirmed;
        }
    });
    document.addEventListener("submit", event => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.dataset.confirm) return;
        if (form.dataset.confirmed === "true") return;
        event.preventDefault();
        pendingForm = form;
        title.textContent = form.dataset.confirmTitle || "Please confirm";
        message.textContent = form.dataset.confirm;
        document.getElementById("appConfirmAccept").textContent = form.dataset.confirmAccept || "Continue";
        if (!dialog.open) dialog.showModal();
    }, true);
})();
