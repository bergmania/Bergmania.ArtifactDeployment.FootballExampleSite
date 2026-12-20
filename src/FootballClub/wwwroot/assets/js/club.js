// Football club demo site. MIT licensed, see LICENSE in the repository root.
// Referenced with ?v=<hash of this file>; see Features/Caching/StaticAssetCaching.cs.
(() => {
    "use strict";

    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    // Mobile menu
    const header = document.querySelector("[data-header]");
    const toggle = header?.querySelector("[data-menu-toggle]");
    if (header && toggle) {
        const setOpen = open => {
            header.classList.toggle("is-open", open);
            toggle.setAttribute("aria-expanded", String(open));
        };
        toggle.addEventListener("click", () => setOpen(!header.classList.contains("is-open")));
        document.addEventListener("keydown", e => { if (e.key === "Escape") setOpen(false); });
        window.matchMedia("(min-width: 1025px)").addEventListener("change", e => { if (e.matches) setOpen(false); });
    }

    // Carousels: a scroll-snap track with previous/next buttons and dots
    document.querySelectorAll("[data-carousel]").forEach(carousel => {
        const track = carousel.querySelector(".fc-carousel__track");
        const slides = Array.from(track?.children ?? []);
        const controls = carousel.querySelector(".fc-carousel__controls");
        if (!track || slides.length < 2 || !controls) {
            controls?.remove();
            return;
        }

        const dots = controls.querySelector(".fc-carousel__dots");
        const label = dots?.dataset.label ?? "";
        const buttons = slides.map((_, i) => {
            const b = document.createElement("button");
            b.type = "button";
            b.setAttribute("aria-label", `${label} ${i + 1}`);
            b.addEventListener("click", () => go(i));
            dots?.append(b);
            return b;
        });

        let current = 0;
        const go = i => {
            current = (i + slides.length) % slides.length;
            track.scrollTo({ left: slides[current].offsetLeft - track.offsetLeft, behavior: reducedMotion ? "auto" : "smooth" });
        };
        const mark = () => buttons.forEach((b, i) => b.setAttribute("aria-current", String(i === current)));

        controls.querySelector("[data-prev]")?.addEventListener("click", () => go(current - 1));
        controls.querySelector("[data-next]")?.addEventListener("click", () => go(current + 1));

        const observer = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    current = slides.indexOf(entry.target);
                    mark();
                }
            });
        }, { root: track, threshold: 0.6 });
        slides.forEach(s => observer.observe(s));
        mark();

        // Autoplay with a visible pause button (WCAG 2.2.2). Pointer or keyboard focus inside also pauses it, and
        // it doesn't run while the carousel is off screen.
        const interval = Number(carousel.dataset.autoplay);
        const toggleButton = controls.querySelector("[data-autoplay-toggle]");
        if (interval > 0 && !reducedMotion) {
            let timer = 0;
            let paused = false;
            let hovered = false;
            let visible = true;
            const sync = () => {
                const run = !paused && !hovered && visible;
                if (run && !timer) {
                    timer = setInterval(() => go(current + 1), interval);
                } else if (!run && timer) {
                    clearInterval(timer);
                    timer = 0;
                }
                if (toggleButton) {
                    toggleButton.setAttribute("aria-label", paused ? toggleButton.dataset.labelPlay : toggleButton.dataset.labelPause);
                    toggleButton.querySelector("[data-icon-pause]").hidden = paused;
                    toggleButton.querySelector("[data-icon-play]").hidden = !paused;
                }
            };
            toggleButton?.removeAttribute("hidden");
            toggleButton?.addEventListener("click", () => { paused = !paused; sync(); });
            carousel.addEventListener("pointerenter", () => { hovered = true; sync(); });
            carousel.addEventListener("pointerleave", () => { hovered = false; sync(); });
            // Keyboard users stop it for good by moving focus into it, as before.
            carousel.addEventListener("focusin", e => { if (e.target !== toggleButton) { paused = true; sync(); } });
            new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; sync(); }).observe(carousel);
            sync();
        } else {
            toggleButton?.remove();
        }
    });

    // Countdown to kick-off
    document.querySelectorAll("[data-countdown]").forEach(el => {
        const kickoff = new Date(el.dataset.kickoff).getTime();
        if (Number.isNaN(kickoff)) {
            return;
        }

        const parts = ["days", "hours", "minutes", "seconds"].map(unit => ({
            unit,
            value: el.querySelector(`[data-unit="${unit}"] strong`),
            label: el.querySelector(`[data-unit="${unit}"] span`),
            one: el.dataset[unit.slice(0, -1)],
            many: el.dataset[unit],
        }));

        const tick = () => {
            let left = Math.max(0, Math.floor((kickoff - Date.now()) / 1000));
            const values = [Math.floor(left / 86400), Math.floor(left / 3600) % 24, Math.floor(left / 60) % 60, left % 60];
            parts.forEach((p, i) => {
                if (p.value) p.value.textContent = String(values[i]).padStart(2, "0");
                if (p.label) p.label.textContent = values[i] === 1 ? p.one : p.many;
            });
            return left > 0;
        };

        if (tick()) {
            const timer = setInterval(() => { if (!tick()) clearInterval(timer); }, 1000);
        }
    });

    // Count statistics up when they scroll into view, and fade sections in
    const counters = document.querySelectorAll("[data-count]");
    const reveals = document.querySelectorAll("[data-reveal]");
    if ("IntersectionObserver" in window) {
        const io = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (!entry.isIntersecting) return;
                const el = entry.target;
                io.unobserve(el);
                if (el.hasAttribute("data-reveal")) {
                    el.classList.add("is-visible");
                    return;
                }

                const target = Number(el.dataset.count);
                if (reducedMotion || !Number.isFinite(target)) return;
                const start = performance.now();
                const duration = 1400;
                const step = now => {
                    const t = Math.min(1, (now - start) / duration);
                    el.textContent = Math.round(target * (1 - Math.pow(1 - t, 3))).toLocaleString(document.documentElement.lang);
                    if (t < 1) requestAnimationFrame(step);
                };
                requestAnimationFrame(step);
            });
        }, { threshold: 0.2 });
        counters.forEach(c => io.observe(c));
        reveals.forEach(r => io.observe(r));
    } else {
        reveals.forEach(r => r.classList.add("is-visible"));
    }

    // Lightbox for the gallery and the video
    const dialog = document.querySelector("[data-dialog]");
    if (dialog) {
        const body = dialog.querySelector("[data-dialog-body]");
        const caption = dialog.querySelector("[data-dialog-caption]");
        dialog.querySelector("[data-dialog-close]")?.addEventListener("click", () => dialog.close());
        dialog.addEventListener("click", e => { if (e.target === dialog) dialog.close(); });
        dialog.addEventListener("close", () => { body.replaceChildren(); });

        // The server only emits embed URLs on these hosts; check again so a bad value never reaches a frame.
        const videoHosts = ["www.youtube-nocookie.com", "player.vimeo.com"];
        const safeUrl = (value, hosts) => {
            try {
                const url = new URL(value, location.href);
                const sameOrigin = url.origin === location.origin;
                return (url.protocol === "https:" || sameOrigin) && (!hosts || hosts.includes(url.hostname)) ? url.href : null;
            } catch {
                return null;
            }
        };

        document.addEventListener("click", e => {
            const trigger = e.target.closest("[data-lightbox], [data-video]");
            if (!trigger) return;
            const src = trigger.hasAttribute("data-video")
                ? safeUrl(trigger.dataset.video, videoHosts)
                : safeUrl(trigger.dataset.lightbox);
            if (!src) return;
            e.preventDefault();
            if (trigger.hasAttribute("data-video")) {
                const frame = document.createElement("iframe");
                frame.src = src;
                frame.sandbox = "allow-scripts allow-same-origin allow-presentation";
                frame.title = trigger.dataset.caption ?? "";
                frame.allow = "autoplay; encrypted-media; picture-in-picture";
                frame.allowFullscreen = true;
                body.replaceChildren(frame);
            } else {
                const img = document.createElement("img");
                img.src = src;
                img.alt = trigger.dataset.caption ?? "";
                body.replaceChildren(img);
            }
            caption.textContent = trigger.dataset.caption ?? "";
            dialog.showModal();
        });
    }

    // Lazy forms: the footer's newsletter form comes from <club home>/newsletterForm, so the page itself carries no
    // anti-forgery token and can be output cached. The form would post back to the fragment's URL, so it is pointed
    // at the page, with the holder's id as the fragment: after the submit the browser scrolls back to it, which loads
    // the thank-you message into view. Scripts in fetched HTML don't run, so the Forms script is loaded here once and then told to pick
    // up the new form. It is only fetched when the footer comes near the viewport, so a visit that never scrolls
    // that far costs the server nothing beyond the cached page.
    const loadForm = async holder => {
        const url = new URL(holder.dataset.lazyForm, location.href);
        if (url.origin !== location.origin) return;
        try {
            const response = await fetch(url, { credentials: "same-origin" });
            if (!response.ok) return;
            const template = document.createElement("template");
            template.innerHTML = await response.text();
            const scripts = Array.from(template.content.querySelectorAll("script"));
            scripts.forEach(script => script.remove());
            template.content.querySelectorAll("form").forEach(form => form.setAttribute("action", `${location.pathname}#${holder.id}`));
            holder.replaceChildren(template.content);
            holder.removeAttribute("aria-busy");

            // data-ready says the form is wired up and validates in the browser (the tests wait for it).
            const reinitialize = () => {
                document.dispatchEvent(new CustomEvent("umbracoFormsReinitialize", { detail: { element: holder } }));
                holder.dataset.ready = "true";
            };
            const formsScript = scripts
                .map(script => script.getAttribute("src"))
                .find(src => src?.startsWith("/App_Plugins/UmbracoForms/"));
            if (window.UmbracoForms || !formsScript) {
                reinitialize();
                return;
            }
            const script = document.createElement("script");
            script.src = formsScript;
            script.addEventListener("load", reinitialize);
            document.head.append(script);
        } catch {
            // The page works without the newsletter form.
        }
    };
    const lazyForms = document.querySelectorAll("[data-lazy-form]");
    if ("IntersectionObserver" in window) {
        const observer = new IntersectionObserver(entries => entries.forEach(entry => {
            if (!entry.isIntersecting) return;
            observer.unobserve(entry.target);
            loadForm(entry.target);
        }), { rootMargin: "600px 0px" });
        lazyForms.forEach(holder => observer.observe(holder));
    } else {
        lazyForms.forEach(loadForm);
    }
})();
