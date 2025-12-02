// ===== CART JAVASCRIPT - ORILUNE MELODY =====

// ===== ADD TO CART =====
// Thêm sản phẩm vào giỏ hàng (dùng cho product card)
async function addToCart(productId, quantity = 1) {
    try {
        const response = await fetch('/Cart/AddToCart', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify({
                MaNhacCu: productId,
                SoLuong: quantity
            })
        });

        // Nếu 401 Unauthorized, redirect về login
        if (response.status === 401) {
            showNotification('error', 'Vui lòng đăng nhập để thêm vào giỏ hàng');
            setTimeout(() => {
                window.location.href = '/Account/Login?returnUrl=' + encodeURIComponent(window.location.pathname);
            }, 2000);
            return;
        }

        const result = await response.json();

        if (result.success) {
            // Hiển thị thông báo thành công
            showNotification('success', result.message);

            // Cập nhật cart badge trên header
            updateCartBadge(result.cartItemCount);
        } else {
            // Hiển thị thông báo lỗi
            showNotification('error', result.message);

            // Nếu message yêu cầu đăng nhập, redirect về login sau 2 giây
            if (result.message && result.message.includes('đăng nhập')) {
                setTimeout(() => {
                    window.location.href = '/Account/Login?returnUrl=' + encodeURIComponent(window.location.pathname);
                }, 2000);
            }
        }
    } catch (error) {
        console.error('Error adding to cart:', error);
        showNotification('error', 'Có lỗi xảy ra, vui lòng thử lại');
    }
}

// Thêm vào giỏ từ trang Details (có quantity selector)
async function addToCartFromDetails(productId) {
    const quantityInput = document.getElementById('product-quantity');
    const quantity = quantityInput ? parseInt(quantityInput.value) : 1;

    if (quantity <= 0) {
        showNotification('error', 'Số lượng phải lớn hơn 0');
        return;
    }

    await addToCart(productId, quantity);
}

// ===== UPDATE QUANTITY =====
async function updateQuantity(itemId, newQuantity) {
    newQuantity = parseInt(newQuantity);

    if (newQuantity <= 0) {
        showNotification('error', 'Số lượng phải lớn hơn 0');
        return;
    }

    try {
        const response = await fetch('/Cart/UpdateQuantity', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify({
                MaChiTietGioHang: itemId,
                SoLuong: newQuantity
            })
        });

        const result = await response.json();

        if (result.success) {
            // Cập nhật số lượng trong input
            const quantityInput = document.querySelector(`input[data-item-id="${itemId}"]`);
            if (quantityInput) {
                quantityInput.value = newQuantity;
            }

            // Cập nhật tổng tiền của item
            if (result.data && result.data.itemTotal) {
                const totalElement = document.querySelector(`[data-total-id="${itemId}"]`);
                if (totalElement) {
                    totalElement.textContent = formatCurrency(result.data.itemTotal);
                }
            }

            // Cập nhật tổng tiền giỏ hàng
            updateCartSummary(result.cartTotal, result.cartItemCount);

            showNotification('success', result.message);
        } else {
            showNotification('error', result.message);
        }
    } catch (error) {
        console.error('Error updating quantity:', error);
        showNotification('error', 'Có lỗi xảy ra, vui lòng thử lại');
    }
}

// ===== REMOVE ITEM =====
async function removeItem(itemId) {
    if (!confirm('Bạn có chắc muốn xóa sản phẩm này khỏi giỏ hàng?')) {
        return;
    }

    try {
        const response = await fetch(`/Cart/RemoveItem?id=${itemId}`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
            }
        });

        const result = await response.json();

        if (result.success) {
            // Xóa item khỏi DOM với animation
            const itemElement = document.querySelector(`[data-item-id="${itemId}"]`);
            if (itemElement) {
                itemElement.style.transition = 'all 0.3s';
                itemElement.style.opacity = '0';
                itemElement.style.transform = 'translateX(-20px)';

                setTimeout(() => {
                    itemElement.remove();

                    // Nếu giỏ hàng trống, reload trang để hiển thị empty state
                    if (result.cartItemCount === 0) {
                        window.location.reload();
                    }
                }, 300);
            }

            // Cập nhật tổng tiền
            updateCartSummary(result.cartTotal, result.cartItemCount);

            showNotification('success', result.message);
        } else {
            showNotification('error', result.message);
        }
    } catch (error) {
        console.error('Error removing item:', error);
        showNotification('error', 'Có lỗi xảy ra, vui lòng thử lại');
    }
}

// ===== CLEAR CART =====
async function clearCart() {
    if (!confirm('Bạn có chắc muốn xóa toàn bộ giỏ hàng?')) {
        return;
    }

    try {
        const response = await fetch('/Cart/Clear', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
            }
        });

        const result = await response.json();

        if (result.success) {
            showNotification('success', result.message);

            // Reload trang để hiển thị empty state
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        } else {
            showNotification('error', result.message);
        }
    } catch (error) {
        console.error('Error clearing cart:', error);
        showNotification('error', 'Có lỗi xảy ra, vui lòng thử lại');
    }
}

// ===== QUANTITY CONTROLS FOR DETAILS PAGE =====
function decreaseQuantity() {
    const input = document.getElementById('product-quantity');
    if (input) {
        const currentValue = parseInt(input.value);
        if (currentValue > 1) {
            input.value = currentValue - 1;
        }
    }
}

function increaseQuantity(maxQuantity) {
    const input = document.getElementById('product-quantity');
    if (input) {
        const currentValue = parseInt(input.value);
        if (currentValue < maxQuantity) {
            input.value = currentValue + 1;
        } else {
            showNotification('warning', `Chỉ còn ${maxQuantity} sản phẩm trong kho`);
        }
    }
}

// ===== HELPER FUNCTIONS =====

// Cập nhật cart badge trên header
function updateCartBadge(count) {
    const badge = document.querySelector('.cart-badge');
    if (badge) {
        badge.textContent = count;
        badge.style.display = count > 0 ? 'flex' : 'none';

        // Animation
        badge.style.transform = 'scale(1.3)';
        setTimeout(() => {
            badge.style.transform = 'scale(1)';
        }, 200);
    }
}

// Cập nhật tổng tiền giỏ hàng
function updateCartSummary(total, itemCount) {
    // Cập nhật subtotal
    const subtotalElement = document.querySelector('.summary-subtotal');
    if (subtotalElement) {
        subtotalElement.textContent = formatCurrency(total);
    }

    // Cập nhật số lượng sản phẩm
    const itemCountElements = document.querySelectorAll('.page-subtitle strong');
    itemCountElements.forEach(el => {
        el.textContent = itemCount;
    });

    // Cập nhật tổng thanh toán (subtotal + shipping)
    const shippingElement = document.querySelector('.summary-shipping');
    const shipping = shippingElement ? parseCurrency(shippingElement.textContent) : 30000;
    const totalAmount = total > 0 ? total + shipping : 0;

    const totalElement = document.querySelector('.summary-total-value');
    if (totalElement) {
        totalElement.textContent = formatCurrency(totalAmount);
    }

    // Cập nhật cart badge
    updateCartBadge(itemCount);
}

// Format số tiền
function formatCurrency(amount) {
    return new Intl.NumberFormat('vi-VN', {
        style: 'decimal',
        minimumFractionDigits: 0,
        maximumFractionDigits: 0
    }).format(amount) + '₫';
}

// Parse số tiền từ string
function parseCurrency(str) {
    return parseInt(str.replace(/[^\d]/g, '')) || 0;
}

// Hiển thị thông báo
function showNotification(type, message) {
    // Xóa notification cũ nếu có
    const existingNotification = document.querySelector('.cart-notification');
    if (existingNotification) {
        existingNotification.remove();
    }

    // Tạo notification mới
    const notification = document.createElement('div');
    notification.className = `cart-notification cart-notification-${type}`;

    // Icon dựa theo type
    let icon = '';
    switch (type) {
        case 'success':
            icon = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"></path>
                        <polyline points="22 4 12 14.01 9 11.01"></polyline>
                    </svg>`;
            break;
        case 'error':
            icon = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <circle cx="12" cy="12" r="10"></circle>
                        <line x1="15" y1="9" x2="9" y2="15"></line>
                        <line x1="9" y1="9" x2="15" y2="15"></line>
                    </svg>`;
            break;
        case 'warning':
            icon = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <circle cx="12" cy="12" r="10"></circle>
                        <line x1="12" y1="8" x2="12" y2="12"></line>
                        <line x1="12" y1="16" x2="12.01" y2="16"></line>
                    </svg>`;
            break;
    }

    notification.innerHTML = `
        <div class="notification-icon">${icon}</div>
        <div class="notification-message">${message}</div>
        <button class="notification-close" onclick="this.parentElement.remove()">
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                <line x1="18" y1="6" x2="6" y2="18"></line>
                <line x1="6" y1="6" x2="18" y2="18"></line>
            </svg>
        </button>
    `;

    // Thêm styles inline
    notification.style.cssText = `
        position: fixed;
        top: 100px;
        right: 30px;
        min-width: 320px;
        max-width: 400px;
        padding: 20px;
        background: white;
        border-radius: 16px;
        box-shadow: 0 8px 30px rgba(0,0,0,0.2);
        z-index: 10000;
        display: flex;
        align-items: center;
        gap: 15px;
        animation: slideInRight 0.3s ease;
    `;

    const iconEl = notification.querySelector('.notification-icon');
    iconEl.style.cssText = `
        width: 40px;
        height: 40px;
        border-radius: 50%;
        display: flex;
        align-items: center;
        justify-content: center;
        flex-shrink: 0;
    `;

    const iconSvg = iconEl.querySelector('svg');
    iconSvg.style.cssText = 'width: 24px; height: 24px;';

    // Colors based on type
    if (type === 'success') {
        iconEl.style.background = '#D4EDDA';
        iconEl.style.color = '#155724';
    } else if (type === 'error') {
        iconEl.style.background = '#F8D7DA';
        iconEl.style.color = '#721C24';
    } else if (type === 'warning') {
        iconEl.style.background = '#FFF3CD';
        iconEl.style.color = '#856404';
    }

    const messageEl = notification.querySelector('.notification-message');
    messageEl.style.cssText = `
        flex: 1;
        font-size: 15px;
        font-weight: 600;
        color: var(--dark-color);
    `;

    const closeBtn = notification.querySelector('.notification-close');
    closeBtn.style.cssText = `
        width: 28px;
        height: 28px;
        border-radius: 50%;
        border: none;
        background: var(--light-bg);
        cursor: pointer;
        display: flex;
        align-items: center;
        justify-content: center;
        transition: all 0.3s;
        flex-shrink: 0;
    `;

    const closeSvg = closeBtn.querySelector('svg');
    closeSvg.style.cssText = 'width: 16px; height: 16px;';

    // Add animation keyframes if not exist
    if (!document.getElementById('notification-styles')) {
        const style = document.createElement('style');
        style.id = 'notification-styles';
        style.textContent = `
            @keyframes slideInRight {
                from {
                    transform: translateX(100%);
                    opacity: 0;
                }
                to {
                    transform: translateX(0);
                    opacity: 1;
                }
            }
            .notification-close:hover {
                background: #e0e0e0 !important;
            }
        `;
        document.head.appendChild(style);
    }

    document.body.appendChild(notification);

    // Tự động ẩn sau 5 giây
    setTimeout(() => {
        notification.style.animation = 'slideInRight 0.3s ease reverse';
        setTimeout(() => notification.remove(), 300);
    }, 5000);
}

// ===== CHECKBOX SELECTION =====

// Toggle chọn tất cả sản phẩm
function toggleSelectAll(checkbox) {
    const itemCheckboxes = document.querySelectorAll('.item-checkbox');
    itemCheckboxes.forEach(cb => {
        cb.checked = checkbox.checked;
    });
    updateCartSummaryFromCheckboxes();
}

// Cập nhật tóm tắt giỏ hàng dựa trên checkbox được chọn
function updateCartSummaryFromCheckboxes() {
    const selectedItems = document.querySelectorAll('.item-checkbox:checked');
    const selectAllCheckbox = document.getElementById('select-all');
    const allCheckboxes = document.querySelectorAll('.item-checkbox');

    // Cập nhật trạng thái "Chọn tất cả"
    if (selectAllCheckbox) {
        selectAllCheckbox.checked = selectedItems.length === allCheckboxes.length;
    }

    // Tính toán tổng tiền chỉ cho sản phẩm được chọn
    let totalAmount = 0;
    let totalQuantity = 0;

    selectedItems.forEach(checkbox => {
        const itemId = checkbox.getAttribute('data-item-id');
        const itemElement = document.querySelector(`.cart-item[data-item-id="${itemId}"]`);

        if (itemElement) {
            const price = parseFloat(itemElement.getAttribute('data-price'));
            const quantity = parseInt(itemElement.getAttribute('data-quantity'));
            totalAmount += price * quantity;
            totalQuantity += quantity;
        }
    });

    // Cập nhật UI
    const subtotalElement = document.querySelector('.summary-subtotal');
    if (subtotalElement) {
        subtotalElement.textContent = formatCurrency(totalAmount);
    }

    // Cập nhật số lượng
    const countElements = document.querySelectorAll('.page-subtitle strong, .summary-row span');
    countElements.forEach(el => {
        if (el.parentElement.textContent.includes('sản phẩm')) {
            el.textContent = totalQuantity;
        }
    });

    // Cập nhật tổng thanh toán
    const shippingElement = document.querySelector('.summary-shipping');
    const shipping = totalAmount > 0 ? (shippingElement ? parseCurrency(shippingElement.textContent) : 30000) : 0;
    const totalPayment = totalAmount + shipping;

    const totalElement = document.querySelector('.summary-total-value');
    if (totalElement) {
        totalElement.textContent = formatCurrency(totalPayment);
    }

    // Visual feedback cho items không được chọn
    allCheckboxes.forEach(checkbox => {
        const itemId = checkbox.getAttribute('data-item-id');
        const itemElement = document.querySelector(`.cart-item[data-item-id="${itemId}"]`);
        if (itemElement) {
            if (checkbox.checked) {
                itemElement.style.opacity = '1';
                itemElement.style.background = 'white';
            } else {
                itemElement.style.opacity = '0.5';
                itemElement.style.background = '#f8f9fa';
            }
        }
    });

    // Disable nút thanh toán nếu không có sản phẩm nào được chọn
    const checkoutBtn = document.querySelector('.btn-checkout');
    if (checkoutBtn) {
        if (selectedItems.length === 0) {
            checkoutBtn.style.opacity = '0.5';
            checkoutBtn.style.pointerEvents = 'none';
            checkoutBtn.style.cursor = 'not-allowed';
        } else {
            checkoutBtn.style.opacity = '1';
            checkoutBtn.style.pointerEvents = 'auto';
            checkoutBtn.style.cursor = 'pointer';
        }
    }
}

// ===== INITIALIZATION =====
document.addEventListener('DOMContentLoaded', function() {
    console.log('🛒 Cart module initialized - Orilune Melody');

    // Load cart count on page load
    loadCartCount();

    // Initialize cart summary based on checkboxes
    updateCartSummaryFromCheckboxes();

    // Validate quantity inputs
    const quantityInputs = document.querySelectorAll('.quantity-input, .qty-input');
    quantityInputs.forEach(input => {
        input.addEventListener('change', function() {
            const min = parseInt(this.min) || 1;
            const max = parseInt(this.max) || 999;
            let value = parseInt(this.value);

            if (isNaN(value) || value < min) {
                this.value = min;
            } else if (value > max) {
                this.value = max;
                showNotification('warning', `Chỉ còn ${max} sản phẩm trong kho`);
            }
        });
    });
});

// Load số lượng item trong giỏ hàng
async function loadCartCount() {
    try {
        const response = await fetch('/Cart/GetCartCount');

        // Nếu 401 Unauthorized, user chưa đăng nhập - không cần hiển thị badge
        if (response.status === 401) {
            updateCartBadge(0);
            return;
        }

        const data = await response.json();

        if (data && typeof data.count !== 'undefined') {
            updateCartBadge(data.count);
        }
    } catch (error) {
        console.error('Error loading cart count:', error);
        updateCartBadge(0);
    }
}

// ===== CHECKOUT MODAL =====

// Mở modal checkout
function openCheckoutModal() {
    const selectedCheckboxes = document.querySelectorAll('.item-checkbox:checked');

    if (selectedCheckboxes.length === 0) {
        showNotification('warning', 'Vui lòng chọn ít nhất 1 sản phẩm để đặt hàng');
        return;
    }

    // Lấy thông tin user để auto-fill (nếu có trong hidden fields hoặc data attributes)
    const userName = document.querySelector('[data-user-name]')?.getAttribute('data-user-name') || '';
    const userPhone = document.querySelector('[data-user-phone]')?.getAttribute('data-user-phone') || '';
    const userAddress = document.querySelector('[data-user-address]')?.getAttribute('data-user-address') || '';

    // Auto-fill form
    document.getElementById('checkout-name').value = userName;
    document.getElementById('checkout-phone').value = userPhone;
    document.getElementById('checkout-address').value = userAddress;

    // Hiển thị danh sách sản phẩm được chọn
    const itemsList = document.getElementById('checkout-items-list');
    itemsList.innerHTML = '';

    let totalAmount = 0;
    let totalQuantity = 0;

    selectedCheckboxes.forEach(checkbox => {
        const itemId = checkbox.getAttribute('data-item-id');
        const itemElement = document.querySelector(`.cart-item[data-item-id="${itemId}"]`);

        if (itemElement) {
            const price = parseFloat(itemElement.getAttribute('data-price'));
            const quantity = parseInt(itemElement.getAttribute('data-quantity'));
            const productName = itemElement.querySelector('.cart-item-name a')?.textContent || '';
            const productImage = itemElement.querySelector('.cart-item-image img')?.src || '';

            totalAmount += price * quantity;
            totalQuantity += quantity;

            // Tạo item HTML
            const itemHtml = `
                <div class="checkout-item">
                    <img src="${productImage}" alt="${productName}" class="checkout-item-image" onerror="this.style.display='none'" />
                    <div class="checkout-item-info">
                        <div class="checkout-item-name">${productName}</div>
                        <div class="checkout-item-meta">
                            Số lượng: ${quantity} × ${formatCurrency(price)}
                        </div>
                    </div>
                    <div class="checkout-item-total">${formatCurrency(price * quantity)}</div>
                </div>
            `;
            itemsList.innerHTML += itemHtml;
        }
    });

    // Cập nhật summary
    document.getElementById('checkout-item-count').textContent = totalQuantity;
    document.getElementById('checkout-subtotal').textContent = formatCurrency(totalAmount);

    const shipping = totalAmount > 0 ? 30000 : 0;
    document.getElementById('checkout-shipping').textContent = formatCurrency(shipping);
    document.getElementById('checkout-total').textContent = formatCurrency(totalAmount + shipping);

    // Hiển thị modal
    const modal = document.getElementById('checkoutModal');
    modal.style.display = 'flex';
    document.body.style.overflow = 'hidden';

    // Animation
    setTimeout(() => {
        modal.classList.add('show');
    }, 10);
}

// Đóng modal checkout
function closeCheckoutModal() {
    const modal = document.getElementById('checkoutModal');
    modal.classList.remove('show');
    document.body.style.overflow = 'auto';

    setTimeout(() => {
        modal.style.display = 'none';
    }, 300);
}

// Xử lý submit form checkout
document.addEventListener('DOMContentLoaded', function() {
    const checkoutForm = document.getElementById('checkoutForm');
    if (checkoutForm) {
        checkoutForm.addEventListener('submit', async function(e) {
            e.preventDefault();

            // Lấy IDs của items được chọn
            const selectedCheckboxes = document.querySelectorAll('.item-checkbox:checked');
            const selectedItemIds = Array.from(selectedCheckboxes).map(cb =>
                parseInt(cb.getAttribute('data-item-id'))
            );

            if (selectedItemIds.length === 0) {
                showNotification('warning', 'Vui lòng chọn ít nhất 1 sản phẩm');
                return;
            }

            // Lấy dữ liệu form
            const formData = {
                SelectedItemIds: selectedItemIds,
                TenNguoiNhan: document.getElementById('checkout-name').value.trim(),
                SoDienThoaiNhan: document.getElementById('checkout-phone').value.trim(),
                DiaChiGiaoHang: document.getElementById('checkout-address').value.trim(),
                GhiChu: document.getElementById('checkout-note').value.trim()
            };

            // Validation
            if (!formData.TenNguoiNhan || !formData.SoDienThoaiNhan || !formData.DiaChiGiaoHang) {
                showNotification('error', 'Vui lòng điền đầy đủ thông tin người nhận');
                return;
            }

            // Disable button để tránh double-click
            const submitBtn = checkoutForm.querySelector('button[type="submit"]');
            submitBtn.disabled = true;
            submitBtn.innerHTML = '<span>Đang xử lý...</span>';

            try {
                const response = await fetch('/Cart/PlaceOrder', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                    },
                    body: JSON.stringify(formData)
                });

                const result = await response.json();

                if (result.success) {
                    // Đóng modal
                    closeCheckoutModal();

                    // Hiển thị thông báo thành công
                    showNotification('success', result.message);

                    // Redirect về trang chủ sau 2 giây
                    setTimeout(() => {
                        window.location.href = '/';
                    }, 2000);
                } else {
                    showNotification('error', result.message);
                    submitBtn.disabled = false;
                    submitBtn.innerHTML = `
                        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <polyline points="20 6 9 17 4 12"></polyline>
                        </svg>
                        Xác nhận đặt hàng
                    `;
                }
            } catch (error) {
                console.error('Error placing order:', error);
                showNotification('error', 'Có lỗi xảy ra khi đặt hàng. Vui lòng thử lại.');
                submitBtn.disabled = false;
                submitBtn.innerHTML = `
                    <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <polyline points="20 6 9 17 4 12"></polyline>
                    </svg>
                    Xác nhận đặt hàng
                `;
            }
        });
    }
});
