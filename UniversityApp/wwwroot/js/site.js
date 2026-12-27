// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Adjust wheel increments on focused date and time fields. Keyboard entry and
// the native pickers retain their usual precision.
document.addEventListener("wheel", event => {
    const input = event.target;
    if (!(input instanceof HTMLInputElement) || document.activeElement !== input ||
        input.disabled || input.readOnly || !["date", "time"].includes(input.type) || !input.value || event.ctrlKey) return;

    event.preventDefault();
    const unit = event.deltaMode === 1 ? 16 : event.deltaMode === 2 ? window.innerHeight : 1;
    const delta = event.deltaY * unit;
    if (!delta) return;
    let state = input.wheelAdjustment || { amount: 0, time: 0 };
    if (Date.now() - state.time > 400 || Math.sign(state.amount) !== Math.sign(delta)) state.amount = 0;
    state.time = Date.now();
    state.amount += delta;
    input.wheelAdjustment = state;

    const threshold = input.type === "date" ? 100 : 300;
    const ticks = Math.trunc(state.amount / threshold);
    if (!ticks) return;
    state.amount -= ticks * threshold;
    const steps = -ticks * (input.type === "date" ? 7 : 1);
    const previous = input.value;
    try {
        if (steps > 0) input.stepUp(steps);
        else input.stepDown(-steps);
    } catch { return; }
    if (input.value !== previous) {
        input.dispatchEvent(new Event("input", { bubbles: true }));
        input.dispatchEvent(new Event("change", { bubbles: true }));
    }
}, { passive: false });
