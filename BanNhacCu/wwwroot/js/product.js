// ===== PRODUCT PAGE JAVASCRIPT =====

document.addEventListener('DOMContentLoaded', function() {

    // ===== VIEW TOGGLE (Grid/List) =====
    const viewButtons = document.querySelectorAll('.view-btn');
    const productsContainer = document.querySelector('.products-container');
    const viewModeInput = document.querySelector('input[name="viewMode"]');

    viewButtons.forEach(button => {
        button.addEventListener('click', function() {
            const viewMode = this.getAttribute('data-view');

            // Update active state
            viewButtons.forEach(btn => btn.classList.remove('active'));
            this.classList.add('active');

            // Update container class
            productsContainer.classList.remove('grid-view', 'list-view');
            productsContainer.classList.add(`${viewMode}-view`);

            // Update hidden input để giữ view mode khi submit form
            if (viewModeInput) {
                viewModeInput.value = viewMode;
            }

            // Lưu preference vào localStorage
            localStorage.setItem('productViewMode', viewMode);
        });
    });

    // Khôi phục view mode từ localStorage
    const savedViewMode = localStorage.getItem('productViewMode');
    if (savedViewMode) {
        const button = document.querySelector(`.view-btn[data-view="${savedViewMode}"]`);
        if (button) {
            button.click();
        }
    }

    // ===== TABS (Product Details Page) =====
    const tabButtons = document.querySelectorAll('.tab-btn');
    const tabContents = document.querySelectorAll('.tab-content');

    tabButtons.forEach(button => {
        button.addEventListener('click', function() {
            const tabName = this.getAttribute('data-tab');

            // Remove active class from all tabs
            tabButtons.forEach(btn => btn.classList.remove('active'));
            tabContents.forEach(content => content.classList.remove('active'));

            // Add active class to clicked tab
            this.classList.add('active');
            const targetContent = document.querySelector(`.tab-content[data-tab="${tabName}"]`);
            if (targetContent) {
                targetContent.classList.add('active');
            }
        });
    });

    // ===== FILTER AUTO-SUBMIT =====
    const filterSelects = document.querySelectorAll('.filter-select');
    filterSelects.forEach(select => {
        select.addEventListener('change', function() {
            // Auto submit form khi thay đổi filter
            // Bỏ comment dòng dưới nếu muốn tự động submit
            // this.closest('form').submit();
        });
    });

    // ===== SEARCH INPUT ENTER KEY =====
    const searchInput = document.querySelector('.search-input');
    if (searchInput) {
        searchInput.addEventListener('keypress', function(e) {
            if (e.key === 'Enter') {
                e.preventDefault();
                this.closest('form').submit();
            }
        });
    }

    // ===== PRICE INPUT VALIDATION =====
    const priceInputs = document.querySelectorAll('.price-input');
    priceInputs.forEach(input => {
        input.addEventListener('input', function() {
            // Chỉ cho phép nhập số
            this.value = this.value.replace(/[^0-9]/g, '');
        });
    });

    // ===== SMOOTH SCROLL TO TOP =====
    const pageLinks = document.querySelectorAll('.page-link');
    pageLinks.forEach(link => {
        link.addEventListener('click', function(e) {
            // Scroll smooth to top khi chuyển trang
            window.scrollTo({
                top: 0,
                behavior: 'smooth'
            });
        });
    });

    // ===== ADD TO CART & BUY NOW =====
    // Đã được implement trong cart.js
    // Functions: addToCart(), addToCartFromDetails()

    // ===== PRICE RANGE SLIDER (Optional Enhancement) =====
    // Có thể thêm range slider thay vì input box để UX tốt hơn
    // Cần thư viện như noUiSlider hoặc tự implement

    // ===== IMAGE LAZY LOADING =====
    if ('IntersectionObserver' in window) {
        const imageObserver = new IntersectionObserver((entries, observer) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    const img = entry.target;
                    if (img.dataset.src) {
                        img.src = img.dataset.src;
                        img.removeAttribute('data-src');
                        observer.unobserve(img);
                    }
                }
            });
        });

        document.querySelectorAll('img[data-src]').forEach(img => {
            imageObserver.observe(img);
        });
    }

    // ===== FILTER CHIPS (Optional Enhancement) =====
    // Hiển thị các filter đang active dưới dạng chips có thể xóa
    function updateFilterChips() {
        const form = document.querySelector('.filter-form');
        if (!form) return;

        const searchTerm = form.querySelector('[name="searchTerm"]')?.value;
        const categoryId = form.querySelector('[name="categoryId"]')?.value;
        const minPrice = form.querySelector('[name="minPrice"]')?.value;
        const maxPrice = form.querySelector('[name="maxPrice"]')?.value;

        // TODO: Create and display filter chips
        // TODO: Add remove functionality for each chip
    }

    // ===== PRODUCT CARD ANIMATIONS =====
    if ('IntersectionObserver' in window) {
        const cardObserver = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.style.opacity = '0';
                    entry.target.style.transform = 'translateY(20px)';

                    setTimeout(() => {
                        entry.target.style.transition = 'all 0.5s ease';
                        entry.target.style.opacity = '1';
                        entry.target.style.transform = 'translateY(0)';
                    }, 100);

                    cardObserver.unobserve(entry.target);
                }
            });
        }, {
            threshold: 0.1
        });

        document.querySelectorAll('.product-card').forEach(card => {
            cardObserver.observe(card);
        });
    }

    // ===== BACK TO TOP BUTTON (Optional) =====
    const createBackToTopButton = () => {
        const button = document.createElement('button');
        button.innerHTML = '↑';
        button.className = 'back-to-top';
        button.style.cssText = `
            position: fixed;
            bottom: 30px;
            right: 30px;
            width: 50px;
            height: 50px;
            border-radius: 50%;
            background: linear-gradient(135deg, var(--primary-color), var(--accent-color));
            color: white;
            border: none;
            font-size: 24px;
            cursor: pointer;
            opacity: 0;
            visibility: hidden;
            transition: all 0.3s;
            box-shadow: 0 4px 12px rgba(0,0,0,0.2);
            z-index: 1000;
        `;

        button.addEventListener('click', () => {
            window.scrollTo({
                top: 0,
                behavior: 'smooth'
            });
        });

        document.body.appendChild(button);

        window.addEventListener('scroll', () => {
            if (window.pageYOffset > 300) {
                button.style.opacity = '1';
                button.style.visibility = 'visible';
            } else {
                button.style.opacity = '0';
                button.style.visibility = 'hidden';
            }
        });
    };

    createBackToTopButton();

});

// ===== UTILITY FUNCTIONS =====

// Format currency
function formatCurrency(amount) {
    return new Intl.NumberFormat('vi-VN', {
        style: 'currency',
        currency: 'VND'
    }).format(amount);
}

// Get stars HTML
function getStarsHTML(rating) {
    let stars = '';
    for (let i = 1; i <= 5; i++) {
        if (i <= rating) {
            stars += '★';
        } else if (i - 0.5 <= rating) {
            stars += '★';
        } else {
            stars += '☆';
        }
    }
    return stars;
}

// Debounce function for search
function debounce(func, wait) {
    let timeout;
    return function executedFunction(...args) {
        const later = () => {
            clearTimeout(timeout);
            func(...args);
        };
        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
    };
}
