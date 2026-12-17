document.addEventListener("DOMContentLoaded", () => {
    const publicNavbar = document.getElementById("mcPublicNavbar");
    if (publicNavbar) {
        const navLinks = publicNavbar.querySelectorAll("[data-nav-target]");
        const path = window.location.pathname.toLowerCase();
        const isBookPage = path.includes("/book");

        const setActiveNav = (target) => {
            navLinks.forEach((link) => {
                link.classList.toggle("active", link.getAttribute("data-nav-target") === target);
            });
        };

        if (isBookPage) {
            setActiveNav("book");
        } else {
            const sections = ["workflow", "services", "pricing"]
                .map((id) => document.getElementById(id))
                .filter(Boolean);

            const updateScrollSpy = () => {
                const scrollPos = window.scrollY + 140;
                let current = "";
                sections.forEach((sec) => {
                    if (scrollPos >= sec.offsetTop) {
                        current = sec.id;
                    }
                });
                setActiveNav(current);
            };

            if (sections.length > 0) {
                updateScrollSpy();
                window.addEventListener("scroll", updateScrollSpy, { passive: true });
            }
        }

        const handleScroll = () => {
            if (window.scrollY > 24) {
                publicNavbar.classList.add("scrolled");
            } else {
                publicNavbar.classList.remove("scrolled");
            }
        };
        handleScroll();
        window.addEventListener("scroll", handleScroll, { passive: true });
    }

    const revealElements = document.querySelectorAll(".reveal");
    if (revealElements.length > 0 && "IntersectionObserver" in window) {
        const observer = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.classList.add("revealed");
                    observer.unobserve(entry.target);
                }
            });
        }, { threshold: 0.08 });

        revealElements.forEach(el => observer.observe(el));
    } else {
        revealElements.forEach(el => el.classList.add("revealed"));
    }

    const sidebarToggle = document.getElementById("mcSidebarToggle");
    const sidebar = document.getElementById("mcSidebar");
    const backdrop = document.getElementById("mcSidebarBackdrop");

    if (sidebarToggle && sidebar) {
        sidebarToggle.addEventListener("click", () => {
            sidebar.classList.toggle("open");
            if (backdrop) backdrop.classList.toggle("d-none");
        });
    }

    if (backdrop && sidebar) {
        backdrop.addEventListener("click", () => {
            sidebar.classList.remove("open");
            backdrop.classList.add("d-none");
        });
    }

    document.addEventListener("keydown", (e) => {
        if (e.key === "Escape" && sidebar && sidebar.classList.contains("open")) {
            sidebar.classList.remove("open");
            if (backdrop) backdrop.classList.add("d-none");
        }
    });

    if (window.toastr) {
        const isRtl = (window.mcGetLanguage ? window.mcGetLanguage() : "ar") === "ar";
        toastr.options = {
            closeButton: true,
            progressBar: true,
            positionClass: isRtl ? "toast-bottom-left" : "toast-bottom-right",
            timeOut: 4000,
            rtl: isRtl
        };
    }

    // Subtle entrance animation for dashboard & internal cards
    const prefersReduced = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (!prefersReduced) {
        const cards = document.querySelectorAll(".mc-content .ap-surface, .mc-content .mc-card, .mc-content .ap-stat-strip, .ap-auth-box");
        cards.forEach((card, index) => {
            if (card.classList.contains("reveal")) return;
            card.classList.add("mc-enter");
            card.style.animationDelay = `${Math.min(index * 45, 240)}ms`;
        });
    }
});

window.mcConfirmSubmit = function (formElement, title, text) {
    if (!window.Swal) {
        return confirm(text || title);
    }
    if (window.event) window.event.preventDefault();
    const t = window.mcT || ((k) => k);
    const isDark = (window.mcGetTheme ? window.mcGetTheme() : "light") === "dark";
    Swal.fire({
        title: title || t("js.confirm_title"),
        text: text || "",
        icon: "warning",
        background: isDark ? "#1C1C1F" : "#FFFFFF",
        color: isDark ? "#F5F5F7" : "#1D1D1F",
        showCancelButton: true,
        confirmButtonColor: "#C9342D",
        cancelButtonColor: "#6E6E73",
        confirmButtonText: t("js.confirm_yes"),
        cancelButtonText: t("js.confirm_cancel")
    }).then((result) => {
        if (result.isConfirmed) {
            formElement.submit();
        }
    });
    return false;
};

window.mcFormatTime12 = function (value) {
    if (!value) return "";
    const parts = String(value).split("T");
    const timePart = parts.length > 1 ? parts[1] : parts[0];
    const [hStr, mStr] = timePart.split(":");
    const hour = parseInt(hStr, 10);
    const minute = parseInt(mStr, 10);
    if (Number.isNaN(hour) || Number.isNaN(minute)) return String(value);
    const lang = window.mcGetLanguage ? window.mcGetLanguage() : "ar";
    const t = window.mcT || ((k) => (k === "js.am" ? "ص" : "م"));
    const meridiem = hour < 12 ? t("js.am") : t("js.pm");
    const hour12 = hour % 12 === 0 ? 12 : hour % 12;
    const timeStr = `${hour12}:${String(minute).padStart(2, "0")}`;
    const localizedTime = (lang === "ar" && window.mcToArabicDigits) ? window.mcToArabicDigits(timeStr) : timeStr;
    return `${localizedTime} ${meridiem}`;
};

document.addEventListener("DOMContentLoaded", () => {
    const counters = document.querySelectorAll("[data-mc-count]");
    if (counters.length > 0 && "IntersectionObserver" in window) {
        const counterObserver = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (!entry.isIntersecting) return;
                const el = entry.target;
                const target = parseFloat(el.dataset.mcCount || "0");
                const suffix = el.dataset.mcSuffix || "";
                const duration = 1100;
                const startTime = performance.now();

                const step = (now) => {
                    const progress = Math.min(1, (now - startTime) / duration);
                    const eased = 1 - Math.pow(1 - progress, 3);
                    const current = Math.round(target * eased);
                    el.textContent = current.toLocaleString("en-US") + suffix;
                    if (progress < 1) requestAnimationFrame(step);
                };
                requestAnimationFrame(step);
                counterObserver.unobserve(el);
            });
        }, { threshold: 0.25 });

        counters.forEach(c => counterObserver.observe(c));
    }
});
