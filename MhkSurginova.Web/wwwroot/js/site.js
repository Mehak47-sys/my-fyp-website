(() => {
    // === THEME_TOGGLE_START ===
    const themeStorageKey = "mhk-surginova-theme";

    function readStoredTheme() {
        try {
            return localStorage.getItem(themeStorageKey);
        } catch {
            return null;
        }
    }

    function writeStoredTheme(theme) {
        try {
            localStorage.setItem(themeStorageKey, theme);
        } catch {
        }
    }

    function isDarkThemeActive() {
        return document.documentElement.classList.contains("dark-mode");
    }

    function syncThemeButtons(isDark) {
        document.querySelectorAll("[data-theme-toggle]").forEach((button) => {
            const icon = button.querySelector("[data-theme-toggle-icon]");
            if (icon instanceof HTMLElement) {
                icon.textContent = isDark ? "\u2600\uFE0F" : "\uD83C\uDF19";
            }

            button.setAttribute("aria-pressed", String(isDark));
            const label = isDark ? "Switch to day mode" : "Switch to night mode";
            button.setAttribute("aria-label", label);
            button.setAttribute("title", label);
        });
    }

    function applyTheme(theme, persist) {
        const isDark = theme === "dark";
        document.documentElement.classList.toggle("dark-mode", isDark);
        document.documentElement.dataset.theme = isDark ? "dark" : "light";

        if (document.body) {
            document.body.classList.toggle("dark-mode", isDark);
        }

        if (persist) {
            writeStoredTheme(isDark ? "dark" : "light");
        }

        syncThemeButtons(isDark);
    }

    function initThemeToggle() {
        const startingTheme = readStoredTheme() === "dark" || document.documentElement.classList.contains("dark-mode")
            ? "dark"
            : "light";

        applyTheme(startingTheme, false);

        document.querySelectorAll("[data-theme-toggle]").forEach((button) => {
            button.addEventListener("click", () => {
                applyTheme(isDarkThemeActive() ? "light" : "dark", true);
            });
        });
    }
    // === THEME_TOGGLE_END ===

    // === CURRENCY_SYSTEM_START ===
    const currencyStorageKey = "mhk-surginova-currency";
    const currencyRates = {
        USD: 1,
        GBP: 0.79,
        JPY: 155,
        CNY: 7.2,
        PKR: 280,
        INR: 83
    };
    const currencySymbols = {
        USD: "$",
        GBP: "£",
        JPY: "¥",
        CNY: "¥",
        PKR: "Rs",
        INR: "₹"
    };
    const currencyFractionDigits = {
        USD: 2,
        GBP: 2,
        JPY: 0,
        CNY: 2,
        PKR: 0,
        INR: 0
    };

    function readStoredCurrency() {
        try {
            return localStorage.getItem(currencyStorageKey);
        } catch {
            return null;
        }
    }

    function writeStoredCurrency(currency) {
        try {
            localStorage.setItem(currencyStorageKey, currency);
        } catch {
        }
    }

    function normalizeCurrency(currency) {
        return Object.prototype.hasOwnProperty.call(currencyRates, currency) ? currency : "USD";
    }

    function formatConvertedPrice(usdPrice, currency) {
        const normalizedCurrency = normalizeCurrency(currency);
        const rate = currencyRates[normalizedCurrency] ?? 1;
        const convertedPrice = usdPrice * rate;

        if (!Number.isFinite(convertedPrice)) {
            return null;
        }

        const fractionDigits = currencyFractionDigits[normalizedCurrency] ?? 2;
        const formattedAmount = convertedPrice.toLocaleString(undefined, {
            minimumFractionDigits: fractionDigits,
            maximumFractionDigits: fractionDigits
        });

        return normalizedCurrency === "PKR" || normalizedCurrency === "INR"
            ? `${currencySymbols[normalizedCurrency]} ${formattedAmount}`
            : `${currencySymbols[normalizedCurrency]}${formattedAmount}`;
    }

    function applyCurrency(currency) {
        const normalizedCurrency = normalizeCurrency(currency);

        document.querySelectorAll("[data-price-usd]").forEach((element) => {
            if (!(element instanceof HTMLElement)) {
                return;
            }

            const rawPrice = element.getAttribute("data-price-usd");
            const usdPrice = Number.parseFloat(rawPrice ?? "");
            if (!Number.isFinite(usdPrice)) {
                return;
            }

            const formattedPrice = formatConvertedPrice(usdPrice, normalizedCurrency);
            if (formattedPrice) {
                element.textContent = formattedPrice;
            }
        });

        document.querySelectorAll("[data-currency-selector]").forEach((selector) => {
            if (selector instanceof HTMLSelectElement) {
                selector.value = normalizedCurrency;
            }
        });

        document.documentElement.dataset.currency = normalizedCurrency;
        writeStoredCurrency(normalizedCurrency);
    }

    function initCurrencySystem() {
        const selectors = Array.from(document.querySelectorAll("[data-currency-selector]"))
            .filter((selector) => selector instanceof HTMLSelectElement);

        const startingCurrency = normalizeCurrency(readStoredCurrency() ?? "USD");
        applyCurrency(startingCurrency);

        selectors.forEach((selector) => {
            selector.addEventListener("change", () => {
                applyCurrency(selector.value);
            });
        });
    }
    // === CURRENCY_SYSTEM_END ===

    // === CHATBOT_START ===
    function initFaqChatbot() {
        const chatbot = document.querySelector("[data-faq-chatbot]");
        if (!(chatbot instanceof HTMLElement)) {
            return;
        }

        const endpoint = chatbot.getAttribute("data-questions-endpoint");
        if (!endpoint) {
            return;
        }

        const toggleButton = chatbot.querySelector("[data-chatbot-toggle]");
        const closeButton = chatbot.querySelector("[data-chatbot-close]");
        const panel = chatbot.querySelector(".faq-chatbot__panel");
        const languageStep = chatbot.querySelector("[data-chatbot-language-step]");
        const languageButtons = Array.from(chatbot.querySelectorAll("[data-language-key]"));
        const toolbar = chatbot.querySelector("[data-chatbot-toolbar]");
        const languageLabel = chatbot.querySelector("[data-chatbot-language-label]");
        const resetButton = chatbot.querySelector("[data-chatbot-reset]");
        const status = chatbot.querySelector("[data-chatbot-status]");
        const questionsContainer = chatbot.querySelector("[data-chatbot-questions]");
        const answerPanel = chatbot.querySelector("[data-chatbot-answer]");
        const answerQuestion = chatbot.querySelector("[data-chatbot-answer-question]");
        const answerCopy = chatbot.querySelector("[data-chatbot-answer-copy]");

        if (!(toggleButton instanceof HTMLButtonElement) ||
            !(closeButton instanceof HTMLButtonElement) ||
            !(panel instanceof HTMLElement) ||
            !(languageStep instanceof HTMLElement) ||
            !(toolbar instanceof HTMLElement) ||
            !(languageLabel instanceof HTMLElement) ||
            !(resetButton instanceof HTMLButtonElement) ||
            !(status instanceof HTMLElement) ||
            !(questionsContainer instanceof HTMLElement) ||
            !(answerPanel instanceof HTMLElement) ||
            !(answerQuestion instanceof HTMLElement) ||
            !(answerCopy instanceof HTMLElement)) {
            return;
        }

        let currentQuestions = [];

        function setOpen(isOpen) {
            chatbot.classList.toggle("is-open", isOpen);
            toggleButton.setAttribute("aria-expanded", String(isOpen));
            panel.setAttribute("aria-hidden", String(!isOpen));

            if (!isOpen) {
                return;
            }

            const focusTarget = currentQuestions.length > 0
                ? questionsContainer.querySelector("button")
                : languageButtons[0];

            window.requestAnimationFrame(() => {
                if (focusTarget instanceof HTMLElement) {
                    focusTarget.focus();
                }
            });
        }

        function setStatus(message, state) {
            status.hidden = false;
            status.dataset.state = state;
            status.textContent = message;
        }

        function clearStatus() {
            status.hidden = true;
            status.textContent = "";
            delete status.dataset.state;
        }

        function resetConversation() {
            currentQuestions = [];
            languageStep.hidden = false;
            toolbar.hidden = true;
            questionsContainer.hidden = true;
            questionsContainer.replaceChildren();
            answerPanel.hidden = true;
            answerQuestion.textContent = "";
            answerCopy.textContent = "";
            clearStatus();
        }

        // === CHATBOT_ANSWERS ===
        function selectQuestion(questionId) {
            const selected = currentQuestions.find((question) => question.id === questionId);
            if (!selected) {
                return;
            }

            Array.from(questionsContainer.querySelectorAll(".faq-chatbot__question")).forEach((button) => {
                button.classList.toggle("is-active", button.getAttribute("data-question-id") === questionId);
            });

            answerQuestion.textContent = selected.question;
            answerCopy.textContent = selected.answer;
            answerPanel.hidden = false;
        }

        // === CHATBOT_QUESTIONS ===
        function renderQuestions(payload) {
            currentQuestions = Array.isArray(payload.questions) ? payload.questions : [];
            languageStep.hidden = true;
            toolbar.hidden = false;
            languageLabel.textContent = payload.languageLabel ?? "";
            clearStatus();
            questionsContainer.replaceChildren();
            questionsContainer.hidden = false;

            currentQuestions.forEach((question) => {
                const button = document.createElement("button");
                button.type = "button";
                button.className = "faq-chatbot__question";
                button.dataset.questionId = question.id;

                const text = document.createElement("span");
                text.textContent = question.question;

                const icon = document.createElement("span");
                icon.className = "material-symbols-outlined";
                icon.setAttribute("aria-hidden", "true");
                icon.textContent = "arrow_outward";

                button.append(text, icon);
                questionsContainer.append(button);
            });

            if (currentQuestions.length === 0) {
                answerPanel.hidden = true;
                setStatus("No FAQ items are available in this language yet.", "empty");
                return;
            }

            const firstButton = questionsContainer.querySelector("button");
            if (firstButton instanceof HTMLElement) {
                firstButton.focus();
            }
        }

        async function loadQuestions(languageKey) {
            languageStep.hidden = true;
            toolbar.hidden = true;
            questionsContainer.hidden = true;
            answerPanel.hidden = true;
            setStatus("Loading questions…", "loading");

            try {
                const response = await fetch(`${endpoint}?language=${encodeURIComponent(languageKey)}`, {
                    headers: {
                        Accept: "application/json"
                    }
                });

                if (!response.ok) {
                    throw new Error(`FAQ request failed with status ${response.status}`);
                }

                const payload = await response.json();
                renderQuestions(payload);
            } catch {
                languageStep.hidden = false;
                questionsContainer.hidden = true;
                answerPanel.hidden = true;
                setStatus("The FAQ could not load right now. Please try again in a moment.", "error");
            }
        }

        // === CHATBOT_LANGUAGE_SWITCH ===
        toggleButton.addEventListener("click", () => {
            setOpen(!chatbot.classList.contains("is-open"));
        });

        closeButton.addEventListener("click", () => {
            setOpen(false);
        });

        resetButton.addEventListener("click", () => {
            resetConversation();
            if (languageButtons[0] instanceof HTMLElement) {
                languageButtons[0].focus();
            }
        });

        languageButtons.forEach((button) => {
            button.addEventListener("click", () => {
                const languageKey = button.getAttribute("data-language-key");
                if (languageKey) {
                    loadQuestions(languageKey);
                }
            });
        });

        questionsContainer.addEventListener("click", (event) => {
            const target = event.target;
            if (!(target instanceof Element)) {
                return;
            }

            const button = target.closest("[data-question-id]");
            if (!(button instanceof HTMLButtonElement)) {
                return;
            }

            const questionId = button.getAttribute("data-question-id");
            if (questionId) {
                selectQuestion(questionId);
            }
        });

        document.addEventListener("click", (event) => {
            if (!chatbot.classList.contains("is-open")) {
                return;
            }

            const target = event.target;
            if (target instanceof Node && !chatbot.contains(target)) {
                setOpen(false);
            }
        });

        document.addEventListener("keydown", (event) => {
            if (event.key === "Escape" && chatbot.classList.contains("is-open")) {
                setOpen(false);
                toggleButton.focus();
            }
        });

        resetConversation();
    }
    // === CHATBOT_END ===

    function initSearchModal() {
        const modal = document.querySelector("[data-search-modal]");
        const openButtons = Array.from(document.querySelectorAll("[data-search-open]"));

        if (!(modal instanceof HTMLElement) || openButtons.length === 0) {
            return;
        }

        const closeButtons = Array.from(modal.querySelectorAll("[data-search-close]"));
        const dialog = modal.querySelector(".search-modal__dialog");
        const input = modal.querySelector("[data-search-input]");

        function setOpen(isOpen) {
            modal.hidden = !isOpen;
            modal.setAttribute("aria-hidden", String(!isOpen));
            document.body.classList.toggle("search-modal-open", isOpen);

            if (isOpen && input instanceof HTMLElement) {
                window.requestAnimationFrame(() => input.focus());
            }
        }

        openButtons.forEach((button) => {
            button.addEventListener("click", () => setOpen(true));
        });

        closeButtons.forEach((button) => {
            button.addEventListener("click", () => setOpen(false));
        });

        modal.addEventListener("click", (event) => {
            if (!(event.target instanceof Node)) {
                return;
            }

            if (dialog instanceof HTMLElement && !dialog.contains(event.target)) {
                setOpen(false);
            }
        });

        document.addEventListener("keydown", (event) => {
            if (event.key === "Escape" && !modal.hidden) {
                setOpen(false);
                if (openButtons[0] instanceof HTMLElement) {
                    openButtons[0].focus();
                }
            }
        });

        setOpen(false);
    }

    function initProductActions() {
        document.addEventListener("click", (event) => {
            const target = event.target;
            if (!(target instanceof Element)) {
                return;
            }

            const detailsLink = target.closest("[data-product-details-link]");
            if (detailsLink instanceof HTMLAnchorElement && detailsLink.href) {
                event.preventDefault();
                window.location.assign(detailsLink.href);
                return;
            }

            const addButton = target.closest("[data-cart-add-button]");
            if (!(addButton instanceof HTMLButtonElement)) {
                return;
            }

            const form = addButton.closest("[data-cart-add-form]");
            if (!(form instanceof HTMLFormElement)) {
                return;
            }

            event.preventDefault();
            form.submit();
        });
    }

    function initLoginWelcomeAnimation() {
        const welcome = document.querySelector("[data-login-welcome]");
        if (!(welcome instanceof HTMLElement)) {
            return;
        }

        const closeTargets = Array.from(welcome.querySelectorAll("[data-login-welcome-close]"));
        let hideTimer = 0;

        function closeWelcome() {
            if (!welcome.isConnected || welcome.classList.contains("is-hiding")) {
                return;
            }

            welcome.classList.add("is-hiding");
            document.body.classList.remove("login-welcome-open");
            window.setTimeout(() => welcome.remove(), 380);
        }

        document.body.classList.add("login-welcome-open");

        closeTargets.forEach((target) => {
            target.addEventListener("click", closeWelcome);
        });

        document.addEventListener("keydown", (event) => {
            if (event.key === "Escape") {
                closeWelcome();
            }
        }, { once: true });

        if (!prefersReducedMotion()) {
            hideTimer = window.setTimeout(closeWelcome, 7200);
        }

        welcome.addEventListener("pointerenter", () => {
            if (hideTimer) {
                window.clearTimeout(hideTimer);
                hideTimer = 0;
            }
        }, { once: true });
    }

    function isPublicStorefront() {
        return document.body instanceof HTMLElement && !document.body.classList.contains("admin-body");
    }

    function isCinematicHome() {
        return document.body instanceof HTMLElement && document.body.classList.contains("public-home");
    }

    function prefersReducedMotion() {
        return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    }

    function supportsFinePointer() {
        return window.matchMedia("(hover: hover) and (pointer: fine)").matches;
    }

    function initCinematicVideos() {
        if (!isCinematicHome() || prefersReducedMotion()) {
            return;
        }

        const allVideos = Array.from(document.querySelectorAll("[data-cinematic-video]"))
            .filter((video) => video instanceof HTMLVideoElement);

        if (allVideos.length === 0) {
            return;
        }

        // Respect videos marked for lazy-loading via `data-lazy-src`.
        // Only auto-initialize videos that do NOT have a lazy-src.
        const lazyVideos = allVideos.filter((v) => Boolean(v.dataset.lazySrc));
        const videos = allVideos.filter((v) => !v.dataset.lazySrc);

        // If there are no eager videos to autoplay, leave lazy videos to opt-in.
        if (videos.length === 0) {
            return;
        }

        let activeIndex = 0;
        let timeoutId = 0;
        let fading = false;

        function markFailed() {
            document.body.classList.remove("video-ready");
            document.body.classList.add("video-failed");
        }

        async function playVideo(video) {
            const promise = video.play();
            if (promise && typeof promise.catch === "function") {
                return promise.catch(() => {
                    markFailed();
                });
            }

            return Promise.resolve();
        }

        function holdTime(video) {
            if (Number.isFinite(video.duration) && video.duration > 3) {
                return Math.max(6500, Math.min((video.duration * 1000) - 1200, 12000));
            }

            return 9000;
        }

        async function crossfade() {
            if (fading || videos.length < 2 || document.body.classList.contains("video-failed")) {
                return;
            }

            fading = true;
            const current = videos[activeIndex];
            const nextIndex = (activeIndex + 1) % videos.length;
            const next = videos[nextIndex];

            const isReady = await waitForVideo(next);
            if (!isReady) {
                fading = false;
                timeoutId = window.setTimeout(crossfade, 3000);
                return;
            }

            next.currentTime = 0;
            await playVideo(next);
            next.classList.add("is-visible");
            current.classList.remove("is-visible");
            activeIndex = nextIndex;

            window.setTimeout(() => {
                current.pause();
                current.currentTime = 0;
                fading = false;
                timeoutId = window.setTimeout(crossfade, holdTime(next));
            }, 1250);
        }

        function waitForVideo(video) {
            video.muted = true;
            video.playsInline = true;
            video.preload = "metadata";
            video.loop = true;

            return new Promise((resolve) => {
                if (video.dataset.ready === "true") {
                    resolve(true);
                    return;
                }

                let settled = false;

                function settle(value) {
                    if (settled) {
                        return;
                    }

                    settled = true;
                    if (value) {
                        video.dataset.ready = "true";
                    }
                    resolve(value);
                }

                if (video.readyState >= 2) {
                    settle(true);
                    return;
                }

                video.addEventListener("loadeddata", () => settle(true), { once: true });
                video.addEventListener("canplay", () => settle(true), { once: true });
                video.addEventListener("error", () => settle(false), { once: true });
                window.setTimeout(() => settle(video.readyState >= 2), 4500);

                try {
                    video.load();
                } catch {
                    settle(false);
                }
            });
        }

        waitForVideo(videos[0])
            .then((isReady) => {
                if (!isReady) {
                    markFailed();
                    return;
                }

                videos.forEach((video) => {
                    video.pause();
                    video.classList.remove("is-visible");
                });

                videos.forEach((video) => video.classList.remove("is-visible"));
                videos[0].classList.add("is-visible");
                playVideo(videos[0]);
                document.body.classList.add("video-ready");
                document.body.classList.remove("video-failed");
                timeoutId = window.setTimeout(crossfade, holdTime(videos[0]));
                videos.slice(1).forEach((video) => waitForVideo(video));
            })
            .catch(markFailed);

        window.addEventListener("pagehide", () => {
            if (timeoutId) {
                window.clearTimeout(timeoutId);
            }
        });
    }

    function initCursorEngine() {
        if (!isPublicStorefront() || prefersReducedMotion() || !supportsFinePointer()) {
            return;
        }

        const root = document.documentElement;
        const trail = document.querySelector("[data-cursor-trail]");
        const dotCount = isCinematicHome() ? 4 : 0;
        const dots = [];
        const dotState = [];
        const target = { x: window.innerWidth / 2, y: window.innerHeight / 2 };
        const current = { x: target.x, y: target.y };

        if (trail instanceof HTMLElement) {
            for (let index = 0; index < dotCount; index += 1) {
                const dot = document.createElement("span");
                dot.className = "cursor-trail__dot";
                const scale = Math.max(0.34, 1 - (index * 0.12));
                dot.style.width = `${0.34 * scale}rem`;
                dot.style.height = `${0.34 * scale}rem`;
                dot.style.opacity = `${Math.max(0.1, 0.42 - (index * 0.07))}`;
                trail.append(dot);
                dots.push(dot);
                dotState.push({ x: current.x, y: current.y });
            }
        }

        document.body.classList.add("cursor-enabled");

        document.addEventListener("pointermove", (event) => {
            target.x = event.clientX;
            target.y = event.clientY;
        }, { passive: true });

        document.addEventListener("pointerover", (event) => {
            const targetElement = event.target;
            if (targetElement instanceof Element && targetElement.closest("a, button, [data-depth-target], .card, .metric-card")) {
                document.body.classList.add("cursor-hovering");
            }
        }, { passive: true });

        document.addEventListener("pointerout", (event) => {
            const targetElement = event.target;
            if (targetElement instanceof Element && targetElement.closest("a, button, [data-depth-target], .card, .metric-card")) {
                document.body.classList.remove("cursor-hovering");
            }
        }, { passive: true });

        function frame() {
            current.x += (target.x - current.x) * 0.16;
            current.y += (target.y - current.y) * 0.16;

            root.style.setProperty("--cursor-x", `${current.x.toFixed(2)}px`);
            root.style.setProperty("--cursor-y", `${current.y.toFixed(2)}px`);
            root.style.setProperty("--shine-x", `${((current.x / window.innerWidth) - 0.5) * 22}px`);
            root.style.setProperty("--shine-y", `${((current.y / window.innerHeight) - 0.5) * 18}px`);

            let previousX = current.x;
            let previousY = current.y;

            dots.forEach((dot, index) => {
                const state = dotState[index];
                const speed = 0.2 - (index * 0.016);
                state.x += (previousX - state.x) * speed;
                state.y += (previousY - state.y) * speed;
                dot.style.transform = `translate3d(${state.x.toFixed(2)}px, ${state.y.toFixed(2)}px, 0) translate3d(-50%, -50%, 0)`;
                previousX = state.x;
                previousY = state.y;
            });

            window.requestAnimationFrame(frame);
        }

        window.requestAnimationFrame(frame);
    }

    function initDepthEngine() {
        if (!isPublicStorefront() || prefersReducedMotion() || !supportsFinePointer()) {
            return;
        }

        const selector = [
            "[data-depth-target]",
            ".card",
            ".metric-card",
            ".form-card",
            ".summary-card",
            ".table-card",
            ".timeline-card",
            ".hero-image"
        ].join(",");

        const elements = Array.from(new Set(Array.from(document.querySelectorAll(selector))))
            .filter((element) => element instanceof HTMLElement);

        let activeElement = null;
        let activeRect = null;
        let pointerX = 0;
        let pointerY = 0;
        let rafId = 0;

        function resetElement(element) {
            element.style.removeProperty("--depth-rx");
            element.style.removeProperty("--depth-ry");
            element.style.removeProperty("--depth-y");
            element.style.removeProperty("--depth-scale");
        }

        function applyDepth() {
            rafId = 0;

            if (!(activeElement instanceof HTMLElement) || !activeRect) {
                return;
            }

            const width = Math.max(activeRect.width, 1);
            const height = Math.max(activeRect.height, 1);
            const offsetX = ((pointerX - activeRect.left) / width) - 0.5;
            const offsetY = ((pointerY - activeRect.top) / height) - 0.5;
            const rotateX = 4 + (-offsetY * 6);
            const rotateY = 4 + (offsetX * 6);

            activeElement.style.setProperty("--depth-rx", `${rotateX.toFixed(2)}deg`);
            activeElement.style.setProperty("--depth-ry", `${rotateY.toFixed(2)}deg`);
            activeElement.style.setProperty("--depth-y", "-10px");
            activeElement.style.setProperty("--depth-scale", "1.05");
        }

        elements.forEach((element) => {
            element.addEventListener("pointerenter", (event) => {
                activeElement = element;
                activeRect = element.getBoundingClientRect();
                pointerX = event.clientX;
                pointerY = event.clientY;
                element.style.zIndex = "25";
                if (!rafId) {
                    rafId = window.requestAnimationFrame(applyDepth);
                }
            }, { passive: true });

            element.addEventListener("pointermove", (event) => {
                if (activeElement !== element) {
                    return;
                }

                pointerX = event.clientX;
                pointerY = event.clientY;

                if (!rafId) {
                    rafId = window.requestAnimationFrame(applyDepth);
                }
            }, { passive: true });

            element.addEventListener("pointerleave", () => {
                activeElement = null;
                activeRect = null;
                element.style.removeProperty("z-index");
                resetElement(element);
            }, { passive: true });
        });

        window.addEventListener("resize", () => {
            if (activeElement instanceof HTMLElement) {
                activeRect = activeElement.getBoundingClientRect();
            }
        }, { passive: true });
    }

    function initMagneticInteractions() {
        if (!isPublicStorefront() || prefersReducedMotion() || !supportsFinePointer()) {
            return;
        }

        const elements = Array.from(document.querySelectorAll(".magnetic-link, .button"))
            .filter((element) => element instanceof HTMLElement);

        elements.forEach((element) => {
            let rect = null;

            element.addEventListener("pointerenter", () => {
                rect = element.getBoundingClientRect();
            }, { passive: true });

            element.addEventListener("pointermove", (event) => {
                if (!rect) {
                    rect = element.getBoundingClientRect();
                }

                const x = ((event.clientX - rect.left) / Math.max(rect.width, 1)) - 0.5;
                const y = ((event.clientY - rect.top) / Math.max(rect.height, 1)) - 0.5;
                element.style.setProperty("--magnet-x", `${(x * 8).toFixed(2)}px`);
                element.style.setProperty("--magnet-y", `${(y * 7).toFixed(2)}px`);
            }, { passive: true });

            element.addEventListener("pointerleave", () => {
                rect = null;
                element.style.removeProperty("--magnet-x");
                element.style.removeProperty("--magnet-y");
            }, { passive: true });
        });
    }

    function initParallaxEngine() {
        if (!isCinematicHome() || prefersReducedMotion()) {
            return;
        }

        const root = document.documentElement;
        const layers = Array.from(document.querySelectorAll("[data-parallax-layer]"))
            .filter((element) => element instanceof HTMLElement);
        let ticking = false;

        function update() {
            ticking = false;
            const scrollY = window.scrollY || window.pageYOffset || 0;
            root.style.setProperty("--video-parallax-y", `${(-scrollY * 0.06).toFixed(2)}px`);
            root.style.setProperty("--glass-parallax-y", `${(-scrollY * 0.035).toFixed(2)}px`);

            layers.forEach((layer) => {
                const factor = Number.parseFloat(layer.getAttribute("data-parallax-layer") ?? "1");
                if (!Number.isFinite(factor) || factor === 1) {
                    layer.style.setProperty("--parallax-y", "0px");
                    return;
                }

                const y = scrollY * (factor - 1) * 0.14;
                layer.style.setProperty("--parallax-y", `${y.toFixed(2)}px`);
            });
        }

        function requestUpdate() {
            if (!ticking) {
                ticking = true;
                window.requestAnimationFrame(update);
            }
        }

        window.addEventListener("scroll", requestUpdate, { passive: true });
        window.addEventListener("resize", requestUpdate, { passive: true });
        update();
    }

    function initLazyMedia() {
        // Add lazy loading to images and iframes where missing
        try {
            document.querySelectorAll('img').forEach((img) => {
                if (!img.hasAttribute('loading')) {
                    img.setAttribute('loading', 'lazy');
                }
                if (!img.hasAttribute('decoding')) {
                    img.setAttribute('decoding', 'async');
                }
            });

            document.querySelectorAll('iframe').forEach((iframe) => {
                if (!iframe.hasAttribute('loading')) {
                    iframe.setAttribute('loading', 'lazy');
                }
            });

            const videos = Array.from(document.querySelectorAll('video[data-lazy-src], video'))
                .filter((video) => video instanceof HTMLVideoElement);

            function prepareVideo(video) {
                video.muted = true;
                video.defaultMuted = true;
                video.loop = true;
                video.playsInline = true;
                video.autoplay = true;
                video.setAttribute('muted', '');
                video.setAttribute('loop', '');
                video.setAttribute('playsinline', '');
                video.setAttribute('autoplay', '');
                video.preload = video.dataset.lazySrc ? 'metadata' : 'auto';
            }

            function loadVideo(video) {
                const src = video.dataset.lazySrc;
                if (src && !video.src) {
                    video.src = src;
                    try { video.load(); } catch {}
                }
            }

            function playVideo(video) {
                loadVideo(video);
                if (video.classList.contains('cinematic-video') && document.body instanceof HTMLElement) {
                    document.body.classList.add('video-ready');
                    document.body.classList.remove('video-failed');
                }
                const promise = video.play();
                if (promise && typeof promise.catch === 'function') {
                    promise.catch(() => {});
                }
            }

            videos.forEach(prepareVideo);

            if (!('IntersectionObserver' in window)) {
                videos.forEach(playVideo);
                return;
            }

            const videoObserver = new IntersectionObserver((entries) => {
                entries.forEach((entry) => {
                    const video = entry.target;
                    if (!(video instanceof HTMLVideoElement)) {
                        return;
                    }

                    if (entry.isIntersecting) {
                        playVideo(video);
                        video.classList.add('is-visible');
                        return;
                    }

                    video.pause();
                });
            }, {
                rootMargin: '420px 0px',
                threshold: 0.12
            });

            videos.forEach((video) => videoObserver.observe(video));
        } catch (e) {
            // non-fatal
        }
    }

    function collectRevealElements(isAdmin) {
        const selector = isAdmin
            ? ".admin-panel, .table-card, .summary-card, .form-card, .metric-card"
            : [
                ".reveal",
                ".section-block > .section-header",
                ".section-block > .section-copy",
                ".section-block .card",
                ".section-block .metric-card",
                ".section-block .form-card",
                ".section-block .table-card",
                ".section-block .summary-card",
                ".section-block .timeline-card"
            ].join(",");

        return Array.from(new Set(Array.from(document.querySelectorAll(selector))))
            .filter((element) => element instanceof HTMLElement);
    }

    function runFallbackReveals(elements) {
        document.body.classList.add("motion-fallback");

        if (!("IntersectionObserver" in window)) {
            elements.forEach((element) => element.classList.add("is-visible"));
            return;
        }

        const observer = new IntersectionObserver((entries) => {
            entries.forEach((entry) => {
                if (!entry.isIntersecting) {
                    return;
                }

                entry.target.classList.add("is-visible");
                observer.unobserve(entry.target);
            });
        }, {
            rootMargin: "0px 0px -8% 0px",
            threshold: 0.12
        });

        elements.forEach((element) => observer.observe(element));
    }

    function initScrollRevealSystem() {
        const isAdmin = document.body instanceof HTMLElement && document.body.classList.contains("admin-body");
        const elements = collectRevealElements(isAdmin);

        if (elements.length === 0) {
            return;
        }

        elements.forEach((element) => element.classList.add("reveal"));
        document.body.classList.add("motion-ready");

        if (prefersReducedMotion()) {
            document.body.classList.add("motion-fallback");
            elements.forEach((element) => element.classList.add("is-visible"));
            return;
        }

        if (window.gsap && window.ScrollTrigger) {
            try {
                window.gsap.registerPlugin(window.ScrollTrigger);

                window.gsap.utils.toArray(".section-block").forEach((section) => {
                    const sectionElements = Array.from(section.querySelectorAll(".reveal"))
                        .filter((element) => element instanceof HTMLElement);

                    if (sectionElements.length === 0) {
                        return;
                    }

                    window.gsap.fromTo(sectionElements, {
                        autoAlpha: 0,
                        y: isAdmin ? 12 : 34,
                        scale: isAdmin ? 1 : 0.985
                    }, {
                        autoAlpha: 1,
                        y: 0,
                        scale: 1,
                        duration: isAdmin ? 0.42 : 0.82,
                        ease: isAdmin ? "power2.out" : "power3.out",
                        stagger: isAdmin ? 0.025 : 0.075,
                        clearProps: "opacity,visibility,transform",
                        scrollTrigger: {
                            trigger: section,
                            start: "top 86%",
                            once: true
                        }
                    });
                });

                elements.slice(0, 4).forEach((element) => element.classList.add("is-visible"));
                return;
            } catch {
                document.body.classList.add("motion-fallback", "motion-disabled");
                elements.forEach((element) => element.classList.add("is-visible"));
                return;
            }
        }

        runFallbackReveals(elements);
    }

    function initCinematicExperience() {
        initScrollRevealSystem();

        if (isCinematicHome()) {
            initCursorEngine();
            initDepthEngine();
            initMagneticInteractions();
            initCinematicVideos();
            initParallaxEngine();
        }
    }

    document.addEventListener("DOMContentLoaded", () => {
        initThemeToggle();
        initCurrencySystem();
        initSearchModal();
        initFaqChatbot();
        initProductActions();
        initLoginWelcomeAnimation();
        initLazyMedia();
        initCinematicExperience();
    });
})();
