// Базовые функции для сайта
let cartInitialized = false;

document.addEventListener('DOMContentLoaded', function () {
    if (!cartInitialized) {
        initializeModals();
        initializeCart();
        initializeAuth();
        checkAuthState();
        cartInitialized = true;
    }
});

// Проверка состояния авторизации
function checkAuthState() {
    fetch('/Account/CheckAuth')
        .then(response => {
            if (!response.ok) {
                throw new Error('Network response was not ok');
            }
            return response.json();
        })
        .then(data => {
            updateAuthUI(data.isAuthenticated ? data.userName : null, data.isAdmin);
        })
        .catch(error => {
            console.error('Auth check error:', error);
            updateAuthUI(null, false);
        });
}

// Функции для работы с аутентификацией
function initializeAuth() {
    // Обработка формы регистрации
    const registerForm = document.getElementById('registerForm');
    if (registerForm) {
        registerForm.addEventListener('submit', handleRegister);
    }

    // Обработка формы входа
    const loginForm = document.getElementById('loginForm');
    if (loginForm) {
        loginForm.addEventListener('submit', handleLogin);
    }
}

// Обработка регистрации
async function handleRegister(e) {
    e.preventDefault();

    const form = e.target;
    const submitBtn = form.querySelector('#registerSubmit');
    const btnText = submitBtn.querySelector('.btn-text');
    const btnSpinner = submitBtn.querySelector('.btn-spinner');
    const errorsContainer = document.getElementById('registerErrors');

    // Показываем загрузку
    btnText.style.display = 'none';
    btnSpinner.style.display = 'inline';
    submitBtn.disabled = true;
    errorsContainer.style.display = 'none';

    try {
        const formData = new FormData(form);

        const response = await fetch(form.action, {
            method: 'POST',
            body: formData,
            headers: {
                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
            }
        });

        const result = await response.json();

        if (result.success) {
            showNotification(result.message, 'success');
            document.getElementById('registerModal').style.display = 'none';
            form.reset();
            updateAuthUI(result.userName, result.isAdmin);
        } else {
            showErrors(errorsContainer, result.errors);
        }
    } catch (error) {
        console.error('Registration error:', error);
        showErrors(errorsContainer, ['Произошла ошибка при регистрации']);
    } finally {
        btnText.style.display = 'inline';
        btnSpinner.style.display = 'none';
        submitBtn.disabled = false;
    }
}

// Обработка входа
async function handleLogin(e) {
    e.preventDefault();

    const form = e.target;
    const submitBtn = form.querySelector('#loginSubmit');
    const btnText = submitBtn.querySelector('.btn-text');
    const btnSpinner = submitBtn.querySelector('.btn-spinner');
    const errorsContainer = document.getElementById('loginErrors');

    // Показываем загрузку
    btnText.style.display = 'none';
    btnSpinner.style.display = 'inline';
    submitBtn.disabled = true;
    errorsContainer.style.display = 'none';

    try {
        const formData = new FormData(form);

        const response = await fetch(form.action, {
            method: 'POST',
            body: formData,
            headers: {
                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
            }
        });

        const result = await response.json();

        if (result.success) {
            showNotification(result.message, 'success');
            document.getElementById('loginModal').style.display = 'none';
            form.reset();

            // Получаем актуальное состояние авторизации
            const authResponse = await fetch('/Account/CheckAuth');
            const authData = await authResponse.json();

            updateAuthUI(authData.userName, authData.isAdmin);
        } else {
            showErrors(errorsContainer, result.errors);
        }
    } catch (error) {
        console.error('Login error:', error);
        showErrors(errorsContainer, ['Произошла ошибка при входе']);
    } finally {
        btnText.style.display = 'inline';
        btnSpinner.style.display = 'none';
        submitBtn.disabled = false;
    }
}

// Обновление интерфейса в зависимости от статуса авторизации
function updateAuthUI(userName = null, isAdmin = false) {
    const authButtons = document.getElementById('authButtons');

    if (!authButtons) return;

    if (userName) {
        let adminPanel = '';
        if (isAdmin) {
            adminPanel = '<a href="/Admin" class="login-btn" style="margin-right: 10px;">Админ-панель</a>';
        }

        authButtons.innerHTML = `
            ${adminPanel}            
            <button class="login-btn" id="logoutBtn">Выйти</button>
        `;

        const logoutBtn = document.getElementById('logoutBtn');
        if (logoutBtn) {
            logoutBtn.addEventListener('click', handleLogout);
        }
    } else {
        authButtons.innerHTML = `
            <button class="login-btn" id="openLogin">Войти</button>
            <button class="register-btn" id="openRegister">Регистрация</button>
        `;

        initializeModals();
    }
}

// Обработка выхода
async function handleLogout() {
    try {
        const response = await fetch('/Account/Logout', {
            method: 'POST',
            headers: {
                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
            }
        });

        const result = await response.json();

        if (result.success) {
            showNotification(result.message, 'success');
            updateAuthUI(null, false);
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        }
    } catch (error) {
        console.error('Logout error:', error);
        showNotification('Ошибка при выходе', 'error');
    }
}

// Показ ошибок
function showErrors(container, errors) {
    if (errors && errors.length > 0) {
        container.innerHTML = errors.map(error => `<div>${error}</div>`).join('');
        container.style.display = 'block';
    }
}

// Инициализация модальных окон
function initializeModals() {
    const loginModal = document.getElementById('loginModal');
    const registerModal = document.getElementById('registerModal');
    const openLoginBtn = document.getElementById('openLogin');
    const openRegisterBtn = document.getElementById('openRegister');
    const closeBtns = document.getElementsByClassName('close');
    const switchToRegister = document.getElementById('switchToRegister');
    const switchToLogin = document.getElementById('switchToLogin');

    if (openLoginBtn) {
        openLoginBtn.addEventListener('click', function () {
            if (loginModal) loginModal.style.display = 'block';
        });
    }

    if (openRegisterBtn) {
        openRegisterBtn.addEventListener('click', function () {
            if (registerModal) registerModal.style.display = 'block';
        });
    }

    for (let i = 0; i < closeBtns.length; i++) {
        closeBtns[i].addEventListener('click', function () {
            const modalId = this.getAttribute('data-modal');
            const modal = document.getElementById(modalId);
            if (modal) modal.style.display = 'none';
        });
    }

    window.addEventListener('click', function (event) {
        if (event.target == loginModal) {
            loginModal.style.display = 'none';
        }
        if (event.target == registerModal) {
            registerModal.style.display = 'none';
        }
    });

    if (switchToRegister) {
        switchToRegister.addEventListener('click', function (e) {
            e.preventDefault();
            if (loginModal) loginModal.style.display = 'none';
            if (registerModal) registerModal.style.display = 'block';
        });
    }

    if (switchToLogin) {
        switchToLogin.addEventListener('click', function (e) {
            e.preventDefault();
            if (registerModal) registerModal.style.display = 'none';
            if (loginModal) loginModal.style.display = 'block';
        });
    }
}

// Функции для работы с корзиной
function initializeCart() {
    document.removeEventListener('click', handleAddToCartClick);
    document.addEventListener('click', handleAddToCartClick);
}

function handleAddToCartClick(e) {
    if (e.target.classList.contains('add-to-cart') && !e.target.disabled) {
        const productId = e.target.getAttribute('data-product-id');
        if (productId) {
            const button = e.target;
            const originalText = button.textContent;

            button.disabled = true;
            button.textContent = 'Добавляем...';

            addToCart(parseInt(productId), 1, button, originalText);
        }
    }
}

function addToCart(productId, quantity = 1, button = null, originalText = null) {
    fetch('/Cart/AddToCart', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
        },
        body: JSON.stringify({
            productId: productId,
            quantity: quantity
        })
    })
        .then(response => {
            if (!response.ok) {
                throw new Error('Network response was not ok');
            }
            return response.json();
        })
        .then(data => {
            if (data.success) {
                showNotification(data.message, 'success');
                updateCartCounter(data.cartItemsCount);
            } else {
                showNotification(data.message, 'error');
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showNotification('Произошла ошибка при добавлении товара в корзину', 'error');
        })
        .finally(() => {
            if (button && originalText) {
                button.disabled = false;
                button.textContent = originalText;
            }
        });
}

function updateCartCounter(count) {
    const counter = document.querySelector('.cart-counter');
    if (counter) {
        counter.textContent = count;
        counter.style.display = count > 0 ? 'flex' : 'none';
    }
}

function showNotification(message, type = 'info') {
    const notification = document.createElement('div');
    notification.className = `alert alert-${type}`;
    notification.textContent = message;
    notification.style.cssText = `
        position: fixed;
        top: 20px;
        right: 20px;
        z-index: 10000;
        min-width: 300px;
        animation: slideIn 0.3s ease-out;
    `;

    document.body.appendChild(notification);

    setTimeout(() => {
        notification.style.animation = 'slideOut 0.3s ease-in';
        setTimeout(() => {
            if (notification.parentNode) {
                notification.parentNode.removeChild(notification);
            }
        }, 300);
    }, 3000);
}

const style = document.createElement('style');
style.textContent = `
    @keyframes slideIn {
        from {
            transform: translateX(100%);
            opacity: 0;
        }
        to {
            transform: translateX(0);
            opacity: 1;
        }
    }
    
    @keyframes slideOut {
        from {
            transform: translateX(0);
            opacity: 1;
        }
        to {
            transform: translateX(100%);
            opacity: 0;
        }
    }
`;
document.head.appendChild(style);

// Предотвращение масштабирования на мобильных устройствах
document.addEventListener('touchstart', function (e) {
    if (e.touches.length > 1) {
        e.preventDefault();
    }
}, { passive: false });

let lastTouchEnd = 0;
document.addEventListener('touchend', function (e) {
    const now = (new Date()).getTime();
    if (now - lastTouchEnd <= 300) {
        e.preventDefault();
    }
    lastTouchEnd = now;
}, false);

// Обновляем инициализацию
document.addEventListener('DOMContentLoaded', function () {
    initializeModals();
    initializeCart();
    initializeAuth(); // Добавляем инициализацию аутентификации
});