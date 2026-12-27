(() => {
    const root = document.getElementById("enrollmentPlanner");
    if (!root) return;
    let data = JSON.parse(document.getElementById("plannerData").textContent);
    const selected = new Map();
    const get = id => document.getElementById(id);
    const dialog = get("plannerDialog");
    const days = ["Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"];
    const time = minutes => String(Math.floor(minutes / 60)).padStart(2, "0") + ":" + String(minutes % 60).padStart(2, "0");
    const meetings = offering => offering.meetings.length
        ? offering.meetings.map(m => days[m.day - 1] + " " + time(m.start) + "–" + time(m.end)).join(", ")
        : "Schedule not assigned";
    const title = o => o.course + " · Group " + o.group;
    const details = o => o.instructor + " · " + o.credits + " credits · " + o.remaining + " seats left";
    const element = (tag, text, className) => {
        const node = document.createElement(tag);
        if (text) node.textContent = text;
        if (className) node.className = className;
        return node;
    };
    const find = id => data.offerings.find(o => o.offeringId === id);
    const chosen = () => [...selected.values()].map(find).filter(Boolean);
    const overlap = (a, b) => a.day === b.day && a.start < b.end && b.start < a.end;
    const conflicts = o => data.offerings.filter(x => x.offeringId !== o.offeringId &&
        (x.enrolled || selected.get(x.courseId) === x.offeringId))
        .some(x => x.meetings.some(a => o.meetings.some(b => overlap(a, b))));
    const feedback = message => { get("plannerFeedback").textContent = message; };
    const choose = o => {
        if (!o.inDepartment || o.enrolled || o.remaining < 1 ||
            data.offerings.some(x => x.courseId === o.courseId && x.enrolled)) return;
        selected.set(o.courseId, o.offeringId);
        if (dialog.open) dialog.close();
        render();
    };
    const remove = o => { selected.delete(o.courseId); if (dialog.open) dialog.close(); render(); };
    const openDialog = (heading, build) => {
        dialog.classList.remove("planner-errors");
        get("plannerDialogTitle").textContent = heading;
        const body = get("plannerDialogBody");
        body.replaceChildren();
        build(body);
        if (!dialog.open) dialog.showModal();
    };
    function showEnrollmentErrors(messages) {
        openDialog("Enrollment error", body => {
            dialog.classList.add("planner-errors");
            const list = element("ul", null, "planner-error-list");
            messages.forEach(message => {
                const row = element("li");
                const separator = message.indexOf(": ");
                if (separator >= 0) {
                    row.append(element("strong", message.slice(0, separator)),
                        element("span", message.slice(separator + 2)));
                } else row.append(element("span", message));
                list.append(row);
            });
            body.append(list);
            const close = element("button", "Close", "btn btn-primary");
            close.type = "button";
            close.onclick = () => dialog.close();
            body.append(close);
        });
    }
    function optionList(body, options, replacing) {
        if (!options.length) body.append(element("p", "No available offerings match this time."));
        options.forEach(o => {
            const button = element("button", null, "planner-option");
            button.type = "button";
            button.append(element("strong", title(o)), element("small", details(o)), element("small", meetings(o)));
            button.disabled = o.enrolled || o.remaining < 1 ||
                data.offerings.some(x => x.courseId === o.courseId && x.enrolled) ||
                selected.get(o.courseId) === o.offeringId;
            button.addEventListener("click", () => {
                if (replacing && replacing.courseId !== o.courseId) selected.delete(replacing.courseId);
                choose(o);
            });
            body.append(button);
        });
    }
    function slotDialog(day, start, end, replacing) {
        openDialog(days[day - 1] + " · " + time(start) + "–" + time(end), body => {
            optionList(body, data.offerings.filter(o => o.inDepartment && !o.enrolled &&
                o.meetings.some(m => overlap(m, { day, start, end }))), replacing);
        });
    }
    function blockDialog(o, meeting) {
        openDialog(title(o), body => {
            body.append(element("p", details(o)), element("p", meetings(o)));
            if (o.enrolled) {
                const withdraw = element("button", "Withdraw", "btn btn-outline-danger me-2");
                withdraw.type = "button";
                withdraw.onclick = () => withdrawExisting(o);
                const change = element("button", "Change", "btn btn-outline-primary");
                change.type = "button";
                change.onclick = () => openDialog("Choose a replacement", body => {
                    body.append(element("p", "Choosing a replacement withdraws this enrollment and adds the new offering to your pending selections."));
                    const alternatives = data.offerings.filter(x => x.courseId === o.courseId && !x.enrolled && x.remaining > 0);
                    if (!alternatives.length) body.append(element("p", "No replacement offerings are available."));
                    alternatives.forEach(x => {
                        const button = element("button", title(x) + " · " + details(x) + " · " + meetings(x), "planner-option");
                        button.type = "button";
                        button.onclick = () => withdrawExisting(o, x);
                        body.append(button);
                    });
                });
                body.append(withdraw, change);
                return;
            }
            const removeButton = element("button", "Remove selection", "btn btn-outline-danger me-2");
            removeButton.type = "button";
            removeButton.onclick = () => remove(o);
            const change = element("button", "Change", "btn btn-outline-primary");
            change.type = "button";
            change.onclick = () => slotDialog(meeting.day, meeting.start, meeting.end, o);
            body.append(removeButton, change);
        });
    }
    function confirmWithdrawal(o, replacement) {
        return new Promise(resolve => {
            openDialog("Confirm withdrawal", body => {
                body.append(element("p", "Withdraw " + title(o) + "?"));
                body.append(element("p", replacement
                    ? "The replacement will be added to your selections. You still need to enroll in it."
                    : "Any grade for this enrollment will also be removed.", "text-muted"));
                const actions = element("div", null, "d-flex gap-2 mt-3");
                const cancel = element("button", "Cancel", "btn btn-outline-secondary");
                cancel.type = "button";
                cancel.onclick = () => dialog.close("cancel");
                const confirm = element("button", "Withdraw", "btn btn-danger");
                confirm.type = "button";
                confirm.onclick = () => dialog.close("withdraw");
                actions.append(cancel, confirm);
                body.append(actions);
            });
            dialog.returnValue = "";
            dialog.addEventListener("close", () => resolve(dialog.returnValue === "withdraw"), { once: true });
        });
    }
    async function withdrawExisting(o, replacement) {
        if (!await confirmWithdrawal(o, replacement)) return;
        try {
            const form = new FormData(get("plannerSubmit"));
            form.append("offeringId", o.offeringId);
            const response = await fetch(root.dataset.withdrawUrl, { method: "POST", body: form });
            const result = await response.json();
            if (!response.ok) throw new Error(result.message || "Withdrawal could not be confirmed.");
            dialog.close();
            await refresh();
            if (replacement) {
                const updated = find(replacement.offeringId);
                if (updated) choose(updated);
            }
            feedback(result.message);
        } catch (e) {
            if (dialog.open) dialog.close();
            feedback(e.message + " Refresh to check your enrollments.");
        }
    }
    function renderWindow() {
        const box = get("plannerWindow");
        const w = data.window;
        const date = value => new Date(/Z$|[+-]\d\d:\d\d$/.test(value) ? value : value + "Z");
        const format = value => date(value).toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });
        if (!w) box.textContent = "No enrollment window is set for the current semester.";
        else if (data.isOpen) {
            const daysLeft = Math.max(0, Math.ceil((date(w.endUtc) - Date.now()) / 86400000));
            box.textContent = "Enrollment closes " + format(w.endUtc) + " · " + daysLeft + " day" + (daysLeft === 1 ? "" : "s") + " remaining";
        } else if (date(w.startUtc) > Date.now()) {
            const daysUntil = Math.ceil((date(w.startUtc) - Date.now()) / 86400000);
            box.textContent = "Enrollment opens " + format(w.startUtc) + " · in " + daysUntil + " day" + (daysUntil === 1 ? "" : "s");
        } else box.textContent = "Enrollment has closed for the current semester.";
        get("plannerWorkspace").hidden = !data.isOpen;
        get("refreshClosed").hidden = data.isOpen;
    }
    function renderGrid() {
        const container = get("plannerGrid");
        container.replaceChildren();
        const visible = data.offerings.filter(o => o.enrolled || selected.get(o.courseId) === o.offeringId);
        const allMeetings = data.offerings.flatMap(o => o.meetings);
        const first = Math.floor(Math.min(480, ...allMeetings.map(m => m.start)) / 60) * 60;
        const last = Math.ceil(Math.max(1020, ...allMeetings.map(m => m.end)) / 60) * 60;
        const height = (last - first) * 1.1;
        const scheduledOfferings = data.offerings.filter(o => o.inDepartment || o.enrolled);
        const grid = element("div", null, "planner-grid");
        const axis = element("div", null, "planner-axis");
        axis.append(element("div", "", "planner-day-title"));
        for (let t = first; t < last; t += 60) axis.append(element("div", time(t), "planner-hour-label"));
        grid.append(axis);
        days.forEach((day, index) => {
            const column = element("div", null, "planner-day");
            const dayHasOfferings = scheduledOfferings.some(o => o.meetings.some(m => m.day === index + 1));
            column.append(element("div", day.slice(0, 3), "planner-day-title" + (dayHasOfferings ? "" : " no-offerings")));
            const body = element("div", null, "planner-day-body");
            body.style.height = height + "px";
            for (let t = first; t < last; t += 60) {
                const slot = element("button", null, "planner-slot");
                slot.type = "button";
                const hasOffering = scheduledOfferings.some(o => o.meetings.some(m =>
                    overlap(m, { day: index + 1, start: t, end: t + 60 })));
                if (hasOffering) {
                    slot.setAttribute("aria-label", day + " at " + time(t) + ", view offerings");
                    slot.onclick = () => slotDialog(index + 1, t, t + 60);
                } else {
                    slot.classList.add("no-offerings");
                    slot.disabled = true;
                    slot.setAttribute("aria-label", day + " at " + time(t) + ", no offerings");
                }
                body.append(slot);
            }
            const events = visible.flatMap(o => o.meetings.filter(m => m.day === index + 1).map(m => ({ o, m })))
                .sort((a, b) => a.m.start - b.m.start);
            const lanes = [];
            events.forEach(event => {
                let lane = lanes.findIndex(end => end <= event.m.start);
                if (lane < 0) lane = lanes.length;
                lanes[lane] = event.m.end;
                event.lane = lane;
            });
            events.forEach(({ o, m, lane }) => {
                const block = element("button", null, "planner-block " + (conflicts(o) ? "conflict" : o.enrolled ? "enrolled" : "selected"));
                block.type = "button";
                block.style.top = ((m.start - first) * 1.1) + "px";
                block.style.height = Math.max(22, (m.end - m.start) * 1.1 - 2) + "px";
                block.style.left = (lane / lanes.length * 100) + "%";
                block.style.width = (100 / lanes.length) + "%";
                block.append(element("strong", o.course), element("small", time(m.start) + "–" + time(m.end)));
                block.title = title(o) + " · " + details(o);
                block.onclick = () => blockDialog(o, m);
                body.append(block);
            });
            column.append(body);
            grid.append(column);
        });
        container.append(grid);
        const unscheduled = visible.filter(o => !o.meetings.length);
        unscheduled.forEach(o => {
            const button = element("button", title(o) + " · Schedule not assigned", "btn btn-sm btn-outline-secondary mt-2 me-2");
            button.type = "button";
            button.onclick = () => blockDialog(o, { day: 1, start: first, end: first + 60 });
            container.append(button);
        });
    }
    function renderCourses() {
        const container = get("plannerCourses");
        container.replaceChildren();
        const groups = new Map();
        const search = get("plannerSearch").value.trim().toLowerCase();
        data.offerings.filter(o => o.inDepartment).forEach(o => {
            if (!groups.has(o.courseId)) groups.set(o.courseId, []);
            groups.get(o.courseId).push(o);
        });
        let displayed = 0;
        groups.forEach((options, courseId) => {
            const matches = o => [o.offeringId, o.course, o.instructor]
                .some(value => value.toLowerCase().includes(search));
            const visible = options.filter(o => matches(o) || o.enrolled || selected.get(courseId) === o.offeringId);
            if (!options.some(matches)) return;
            displayed++;
            const row = element("div", null, "planner-course");
            const label = element("label", options[0].course + " · " + options[0].credits + " credits");
            const select = element("select", null, "form-select");
            select.id = "courseChoice" + courseId;
            label.htmlFor = select.id;
            select.append(new Option("Choose an offering", ""));
            visible.forEach(o => {
                const option = new Option(o.offeringId + " · Group " + o.group + " · " + o.instructor + " · " + meetings(o) +
                    " · " + o.remaining + " seats" + (o.enrolled ? " (Enrolled)" : ""), o.offeringId);
                option.disabled = o.enrolled || options.some(x => x.enrolled) ||
                    (o.remaining < 1 && selected.get(courseId) !== o.offeringId);
                select.append(option);
            });
            const enrolled = options.find(o => o.enrolled);
            select.value = enrolled?.offeringId || selected.get(courseId) || "";
            select.disabled = Boolean(enrolled);
            select.onchange = () => {
                if (!select.value) selected.delete(courseId);
                else selected.set(courseId, select.value);
                render();
            };
            row.append(label, select);
            container.append(row);
        });
        if (!displayed) container.append(element("p", search
            ? "No offerings match your search." : "No offerings available for your department.", "text-muted"));
    }
    function render() {
        renderWindow();
        if (!data.isOpen) return;
        const enrolledCredits = data.offerings.filter(o => o.enrolled).reduce((sum, o) => sum + o.credits, 0);
        const selectedCredits = chosen().reduce((sum, o) => sum + o.credits, 0);
        const projected = enrolledCredits + selectedCredits;
        const remaining = data.creditLimit - projected;
        const creditBox = get("plannerCredits");
        creditBox.textContent = "Semester credits: " + enrolledCredits + " / " + data.creditLimit +
            " enrolled · " + selectedCredits + " selected · " + Math.max(0, remaining) + " left after selection" +
            (remaining < 0 ? " · " + -remaining + " over the limit" : "");
        creditBox.className = "alert mb-3 " + (remaining < 0 ? "alert-danger" : "alert-info");
        renderGrid();
        renderCourses();
        get("enrollSelected").disabled = selected.size === 0;
        get("clearSelected").disabled = selected.size === 0;
    }
    async function refresh() {
        const response = await fetch(root.dataset.refreshUrl, { cache: "no-store" });
        if (!response.ok) throw new Error("Availability could not be refreshed.");
        const next = await response.json();
        if (next.semesterId !== data.semesterId) selected.clear();
        data = next;
        render();
    }
    get("closePlannerDialog").onclick = () => dialog.close();
    get("plannerSearch").addEventListener("input", renderCourses);
    get("clearSelected").onclick = () => { selected.clear(); feedback("Selection cleared."); render(); };
    get("refreshPlanner").onclick = async () => {
        try { await refresh(); feedback("Availability updated."); }
        catch (e) { feedback(e.message); }
    };
    get("refreshClosed").onclick = async () => {
        try { await refresh(); }
        catch (e) { get("plannerWindow").textContent = e.message; }
    };
    get("plannerSubmit").onsubmit = async event => {
        event.preventDefault();
        const button = get("enrollSelected");
        button.disabled = true;
        try {
            const form = new FormData(event.currentTarget);
            [...selected.values()].forEach(id => form.append("offeringIds", id));
            const response = await fetch(event.currentTarget.action, { method: "POST", body: form });
            if (!response.ok) throw new Error("Enrollment could not be confirmed. Refresh before retrying.");
            const result = await response.json();
            const messages = [];
            const errors = [];
            result.results.forEach(r => {
                const o = find(r.offeringId);
                const message = (o ? title(o) : r.offeringId) + ": " + r.message;
                messages.push(message);
                if (!r.success) errors.push(message);
                if (r.success && o) {
                    selected.delete(o.courseId);
                    o.enrolled = true;
                    o.remaining = Math.max(0, o.remaining - 1);
                }
            });
            render();
            feedback(messages.join(" | "));
            if (errors.length) showEnrollmentErrors(errors);
            await refresh();
        } catch (e) { feedback(e.message); showEnrollmentErrors([e.message]); }
        finally { button.disabled = selected.size === 0; }
    };
    render();
})();
