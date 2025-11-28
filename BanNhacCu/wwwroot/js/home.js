// ===== HOME PAGE JAVASCRIPT - ORILUNE MELODY =====

document.addEventListener('DOMContentLoaded', function() {

    // ===== SMOOTH SCROLLING =====
    // Xử lý smooth scroll cho các nút trong hero carousel và navigation
    const smoothScrollLinks = document.querySelectorAll('a[href^="#"]');

    smoothScrollLinks.forEach(link => {
        link.addEventListener('click', function(e) {
            const href = this.getAttribute('href');

            // Chỉ xử lý nếu là anchor link (không phải "#" đơn thuần)
            if (href && href !== '#' && href.startsWith('#')) {
                const targetId = href.substring(1);
                const targetElement = document.getElementById(targetId);

                if (targetElement) {
                    e.preventDefault();

                    // Scroll smooth đến phần tử
                    targetElement.scrollIntoView({
                        behavior: 'smooth',
                        block: 'start'
                    });

                    // Thêm offset cho header nếu có fixed header
                    setTimeout(() => {
                        const headerHeight = document.querySelector('.site-header')?.offsetHeight || 0;
                        if (headerHeight > 0) {
                            window.scrollBy({
                                top: -headerHeight - 20,
                                behavior: 'smooth'
                            });
                        }
                    }, 100);
                }
            }
        });
    });

    // ===== CATEGORY CARDS ANIMATION =====
    // Thêm animation khi scroll đến category cards
    const observerOptions = {
        threshold: 0.1,
        rootMargin: '0px 0px -100px 0px'
    };

    const observer = new IntersectionObserver(function(entries) {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.style.opacity = '0';
                entry.target.style.transform = 'translateY(30px)';

                setTimeout(() => {
                    entry.target.style.transition = 'all 0.6s ease';
                    entry.target.style.opacity = '1';
                    entry.target.style.transform = 'translateY(0)';
                }, entry.target.dataset.delay || 0);

                observer.unobserve(entry.target);
            }
        });
    }, observerOptions);

    // Quan sát category cards
    const categoryCards = document.querySelectorAll('.category-card');
    categoryCards.forEach((card, index) => {
        card.dataset.delay = index * 100; // Stagger animation
        observer.observe(card);
    });

    // Quan sát product cards
    const productCards = document.querySelectorAll('.product-card-home');
    productCards.forEach((card, index) => {
        card.dataset.delay = (index % 4) * 100; // Stagger by 4
        observer.observe(card);
    });

    // ===== STATS COUNTER ANIMATION =====
    // Animate số liệu thống kê khi scroll đến
    const stats = document.querySelectorAll('.stat-number');
    const statsObserver = new IntersectionObserver(function(entries) {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                const target = entry.target;
                const finalValue = target.textContent.replace(/[^0-9]/g, '');

                if (finalValue && !isNaN(finalValue)) {
                    animateCounter(target, parseInt(finalValue));
                }

                statsObserver.unobserve(target);
            }
        });
    }, { threshold: 0.5 });

    stats.forEach(stat => statsObserver.observe(stat));

    function animateCounter(element, target) {
        let current = 0;
        const increment = target / 50; // 50 bước
        const duration = 1500; // 1.5 giây
        const stepTime = duration / 50;

        const timer = setInterval(() => {
            current += increment;
            if (current >= target) {
                element.textContent = target + '+';
                clearInterval(timer);
            } else {
                element.textContent = Math.floor(current) + '+';
            }
        }, stepTime);
    }

    // ===== CAROUSEL ENHANCEMENTS =====
    const carousel = document.getElementById('heroCarousel');
    if (carousel) {
        // Tự động pause carousel khi hover
        carousel.addEventListener('mouseenter', function() {
            const bsCarousel = bootstrap.Carousel.getInstance(carousel);
            if (bsCarousel) {
                bsCarousel.pause();
            }
        });

        carousel.addEventListener('mouseleave', function() {
            const bsCarousel = bootstrap.Carousel.getInstance(carousel);
            if (bsCarousel) {
                bsCarousel.cycle();
            }
        });

        // Thêm keyboard navigation
        document.addEventListener('keydown', function(e) {
            const bsCarousel = bootstrap.Carousel.getInstance(carousel);
            if (!bsCarousel) return;

            if (e.key === 'ArrowLeft') {
                bsCarousel.prev();
            } else if (e.key === 'ArrowRight') {
                bsCarousel.next();
            }
        });
    }

    // ===== PRODUCT CARD INTERACTIONS =====
    // Thêm hiệu ứng khi hover vào product card
    productCards.forEach(card => {
        card.addEventListener('mouseenter', function() {
            this.style.zIndex = '10';
        });

        card.addEventListener('mouseleave', function() {
            this.style.zIndex = '1';
        });
    });

    // ===== LAZY LOADING IMAGES =====
    // Lazy load cho images để tăng performance
    if ('loading' in HTMLImageElement.prototype) {
        const images = document.querySelectorAll('img[loading="lazy"]');
        images.forEach(img => {
            img.src = img.dataset.src || img.src;
        });
    } else {
        // Fallback cho browsers không hỗ trợ native lazy loading
        const imageObserver = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    const img = entry.target;
                    img.src = img.dataset.src || img.src;
                    img.classList.add('loaded');
                    imageObserver.unobserve(img);
                }
            });
        });

        document.querySelectorAll('.product-image img').forEach(img => {
            imageObserver.observe(img);
        });
    }

    // ===== SCROLL TO TOP BUTTON =====
    // Tạo nút scroll to top (nếu cần)
    const scrollBtn = createScrollToTopButton();

    function createScrollToTopButton() {
        const btn = document.createElement('button');
        btn.innerHTML = `
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                <polyline points="18 15 12 9 6 15"></polyline>
            </svg>
        `;
        btn.className = 'scroll-to-top';
        btn.setAttribute('aria-label', 'Scroll to top');
        btn.style.cssText = `
            position: fixed;
            bottom: 30px;
            right: 30px;
            width: 50px;
            height: 50px;
            border-radius: 50%;
            background: linear-gradient(135deg, var(--anime-purple), var(--accent-color));
            border: none;
            color: white;
            cursor: pointer;
            opacity: 0;
            visibility: hidden;
            transition: all 0.3s;
            z-index: 1000;
            box-shadow: 0 4px 15px rgba(157, 78, 221, 0.4);
        `;

        btn.addEventListener('click', () => {
            window.scrollTo({
                top: 0,
                behavior: 'smooth'
            });
        });

        document.body.appendChild(btn);

        // Show/hide button based on scroll position
        window.addEventListener('scroll', () => {
            if (window.scrollY > 300) {
                btn.style.opacity = '1';
                btn.style.visibility = 'visible';
            } else {
                btn.style.opacity = '0';
                btn.style.visibility = 'hidden';
            }
        });

        return btn;
    }

    // ===== PERFORMANCE OPTIMIZATION =====
    // Debounce scroll events
    let scrollTimeout;
    window.addEventListener('scroll', () => {
        if (scrollTimeout) {
            window.cancelAnimationFrame(scrollTimeout);
        }

        scrollTimeout = window.requestAnimationFrame(() => {
            // Các xử lý scroll events ở đây
            updateScrollProgress();
        });
    }, { passive: true });

    function updateScrollProgress() {
        const scrollTop = window.scrollY;
        const docHeight = document.documentElement.scrollHeight - window.innerHeight;
        const scrollPercent = (scrollTop / docHeight) * 100;

        // Có thể dùng để hiển thị progress bar nếu muốn
        // document.querySelector('.scroll-progress')?.style.setProperty('width', scrollPercent + '%');
    }

    // ===== LOG INITIALIZATION =====
    console.log('🎵 Orilune Melody - Home page initialized');
});
