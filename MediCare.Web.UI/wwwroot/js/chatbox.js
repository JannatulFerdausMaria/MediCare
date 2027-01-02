// MediCare chat box (Task 28). Sends the question to /chat/ask and shows the answer.
(function () {
    "use strict";

    var root = document.getElementById("mcChat");
    if (!root) return;

    var el = function (id) { return document.getElementById(id); };
    var panel = el("mccPanel"), openButton = el("mccOpen"), body = el("mccBody"), form = el("mccForm"), input = el("mccInput"), send = el("mccSend");
    var STORE = "mediCareChat";
    var busy = false;

    // The chat stays in this browser tab only. Another person logged in = start empty.
    var state = { owner: root.dataset.owner, open: false, items: [] };
    try {
        var saved = JSON.parse(sessionStorage.getItem(STORE));
        if (saved && saved.owner === state.owner) state = saved;
    } catch (e) { /* start empty */ }

    function save() {
        state.items = state.items.slice(-30);
        try { sessionStorage.setItem(STORE, JSON.stringify(state)); } catch (e) { /* not important */ }
    }

    // textContent (not innerHTML): text from a user or the AI can never run as code.
    function show(item) {
        var box = document.createElement("div");
        box.className = "mcc-msg " + (item.me ? "mcc-me" : "mcc-bot") + (item.alert ? " mcc-alert" : "") + (item.error ? " mcc-error" : "");
        box.textContent = item.text;

        // Only links inside this website.
        var links = (item.links || []).filter(function (l) { return /^\/(?!\/)/.test(l.url); });
        if (links.length) {
            var row = document.createElement("div");
            row.className = "mcc-links";
            links.forEach(function (l) {
                var a = document.createElement("a");
                a.href = l.url;
                a.textContent = l.label;
                row.appendChild(a);
            });
            box.appendChild(row);
        }

        body.appendChild(box);
        return box;
    }

    function add(item) {
        state.items.push(item);
        save();
        return show(item);
    }

    function toBottom() { body.scrollTop = body.scrollHeight; }

    function setOpen(open, focus) {
        panel.hidden = !open;
        openButton.setAttribute("aria-expanded", String(open));
        state.open = open;
        save();
        if (open) toBottom();
        if (focus) (open ? input : openButton).focus();
    }

    function ask(question) {
        question = question.trim();
        if (busy || question.length < 1) return;

        var earlier = state.items.filter(function (i) { return i.me; }).slice(-3).map(function (i) { return i.text; });
        add({ me: true, text: question });
        input.value = "";
        busy = true;
        send.disabled = true;

        var wait = document.createElement("div");
        wait.className = "mcc-msg mcc-bot";
        wait.textContent = "Writing...";
        body.appendChild(wait);
        toBottom();

        var data = new URLSearchParams();
        data.append("question", question);
        earlier.forEach(function (q) { data.append("previous", q); });
        data.append("__RequestVerificationToken", form.querySelector("[name=__RequestVerificationToken]").value);

        fetch(root.dataset.url, { method: "POST", body: data, credentials: "same-origin" })
            .then(function (r) {
                if (r.status === 400) throw new Error("This page is old. Please refresh it and ask again.");
                if (!r.ok) throw new Error("Something went wrong. Please try again.");
                return r.json();
            })
            .then(function (r) {
                wait.remove();
                var box = r.ok ? add({ text: r.answer, links: r.links, alert: r.emergency }) : add({ text: r.error, error: true });
                // Show the start of a long answer, not its end.
                body.scrollTop = Math.min(body.scrollHeight, box.offsetTop - body.offsetTop - 50);
            })
            .catch(function (e) {
                wait.remove();
                show({ text: e instanceof TypeError ? "No connection. Please check your internet and try again." : e.message, error: true });
                toBottom();
            })
            .finally(function () {
                busy = false;
                send.disabled = false;
                input.focus();
            });
    }

    openButton.addEventListener("click", function () { setOpen(panel.hidden, true); });
    el("mccClose").addEventListener("click", function () { setOpen(false, true); });
    panel.addEventListener("keydown", function (e) { if (e.key === "Escape") setOpen(false, true); });
    form.addEventListener("submit", function (e) { e.preventDefault(); ask(input.value); });
    el("mccChips").addEventListener("click", function (e) { if (e.target.tagName === "BUTTON") ask(e.target.textContent); });
    el("mccClear").addEventListener("click", function () {
        state.items = [];
        save();
        body.querySelectorAll(".mcc-me, .mcc-bot").forEach(function (m, i) { if (i > 0) m.remove(); });
        input.focus();
    });

    state.items.forEach(show);
    if (state.open) setOpen(true, false);
})();
