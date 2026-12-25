// POS Terminal — cart lives entirely client-side until checkout.
// Vanilla JS by design (no React/Vue/Blazor per the project brief).
(function () {
    'use strict';

    var data = JSON.parse(document.getElementById('terminal-data').textContent);
    var products = data.Products || [];
    var categories = data.Categories || [];
    var paymentMethods = data.PaymentMethods || [];

    var cart = [];       // [{ productId, name, price, qty, stock }]
    var payments = [];   // [{ methodId, methodName, amount }]
    var activeCategory = '';
    var searchTerm = '';
    var lastReceiptHtml = '';

    // One key per intended sale / customer add. It is reused across retries so
    // a double-submit (or a retry after a lost response) can't create two rows.
    var saleKey = newIdempotencyKey();
    var customerKey = newIdempotencyKey();

    var peso = function (n) { return '\u20b1' + (Math.round(n * 100) / 100).toFixed(2); };

    function newIdempotencyKey() {
        if (window.crypto && typeof window.crypto.randomUUID === 'function') {
            return window.crypto.randomUUID();
        }

        // Fallback for browsers without crypto.randomUUID (non-secure contexts).
        var template = 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx';
        return template.replace(/[xy]/g, function (c) {
            var r = Math.random() * 16 | 0;
            var v = c === 'x' ? r : (r & 0x3 | 0x8);
            return v.toString(16);
        });
    }

    var antiforgeryToken = function () {
        var el = document.querySelector('input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    };

    // ---- Product grid -----------------------------------------------

    function renderGrid() {
        var grid = document.getElementById('terminalGrid');
        var term = searchTerm.trim().toLowerCase();

        var filtered = products.filter(function (p) {
            if (activeCategory && String(p.CategoryID) !== activeCategory) return false;
            if (!term) return true;
            return p.Name.toLowerCase().indexOf(term) !== -1 ||
                   p.SKU.toLowerCase().indexOf(term) !== -1 ||
                   (p.Barcode && p.Barcode.toLowerCase().indexOf(term) !== -1);
        });

        if (filtered.length === 0) {
            grid.innerHTML = '<p class="terminal__empty-grid">No products match.</p>';
            return;
        }

        grid.innerHTML = filtered.map(function (p) {
            var inCart = cart.find(function (c) { return c.productId === p.ProductID; });
            var remaining = p.QuantityOnHand - (inCart ? inCart.qty : 0);
            var outOfStock = remaining <= 0;
            return '' +
                '<button type="button" class="terminal__product-card' + (outOfStock ? ' is-disabled' : '') + '" ' +
                'data-product-id="' + p.ProductID + '"' + (outOfStock ? ' disabled' : '') + '>' +
                '<span class="terminal__product-name">' + escapeHtml(p.Name) + '</span>' +
                '<span class="terminal__product-price">' + peso(p.SellingPrice) + '</span>' +
                '<span class="terminal__product-stock">' + (outOfStock ? 'Out of stock' : remaining + ' left') + '</span>' +
                '</button>';
        }).join('');

        grid.querySelectorAll('.terminal__product-card:not(.is-disabled)').forEach(function (btn) {
            btn.addEventListener('click', function () {
                addToCart(parseInt(btn.getAttribute('data-product-id'), 10));
            });
        });
    }

    function escapeHtml(s) {
        var div = document.createElement('div');
        div.textContent = s;
        return div.innerHTML;
    }

    // ---- Cart ----------------------------------------------------------

    function addToCart(productId) {
        var product = products.find(function (p) { return p.ProductID === productId; });
        if (!product) return;

        var line = cart.find(function (c) { return c.productId === productId; });
        var currentQty = line ? line.qty : 0;
        if (currentQty >= product.QuantityOnHand) return;

        if (line) {
            line.qty += 1;
        } else {
            cart.push({ productId: product.ProductID, name: product.Name, price: product.SellingPrice, qty: 1, stock: product.QuantityOnHand });
        }

        renderCart();
        renderGrid();
    }

    function changeQty(productId, delta) {
        var line = cart.find(function (c) { return c.productId === productId; });
        if (!line) return;

        var next = line.qty + delta;
        if (next <= 0) {
            cart = cart.filter(function (c) { return c.productId !== productId; });
        } else if (next <= line.stock) {
            line.qty = next;
        }

        renderCart();
        renderGrid();
    }

    function removeFromCart(productId) {
        cart = cart.filter(function (c) { return c.productId !== productId; });
        renderCart();
        renderGrid();
    }

    function renderCart() {
        var container = document.getElementById('terminalCartItems');

        if (cart.length === 0) {
            container.innerHTML = '<p class="terminal__empty-cart">Cart is empty — tap a product to add it.</p>';
        } else {
            container.innerHTML = cart.map(function (c) {
                return '' +
                    '<div class="terminal__cart-item" data-product-id="' + c.productId + '">' +
                    '<div class="terminal__cart-item-info">' +
                    '<span class="terminal__cart-item-name">' + escapeHtml(c.name) + '</span>' +
                    '<span class="terminal__cart-item-price">' + peso(c.price) + ' each</span>' +
                    '</div>' +
                    '<div class="terminal__cart-item-qty">' +
                    '<button type="button" class="terminal__qty-btn" data-action="dec">&minus;</button>' +
                    '<span>' + c.qty + '</span>' +
                    '<button type="button" class="terminal__qty-btn" data-action="inc">+</button>' +
                    '</div>' +
                    '<span class="terminal__cart-item-total">' + peso(c.price * c.qty) + '</span>' +
                    '<button type="button" class="terminal__remove-btn" data-action="remove" title="Remove">' +
                    '<i class="fa-solid fa-xmark"></i></button>' +
                    '</div>';
            }).join('');

            container.querySelectorAll('.terminal__cart-item').forEach(function (row) {
                var productId = parseInt(row.getAttribute('data-product-id'), 10);
                row.querySelector('[data-action="dec"]').addEventListener('click', function () { changeQty(productId, -1); });
                row.querySelector('[data-action="inc"]').addEventListener('click', function () { changeQty(productId, 1); });
                row.querySelector('[data-action="remove"]').addEventListener('click', function () { removeFromCart(productId); });
            });
        }

        updateTotals();
    }

    // ---- Totals & payments ---------------------------------------------

    function subtotal() {
        return cart.reduce(function (sum, c) { return sum + c.price * c.qty; }, 0);
    }

    function discount() {
        return Math.max(0, parseFloat(document.getElementById('terminalDiscount').value) || 0);
    }

    function tax() {
        return Math.max(0, parseFloat(document.getElementById('terminalTax').value) || 0);
    }

    function total() {
        return Math.max(0, subtotal() - discount() + tax());
    }

    function tendered() {
        return payments.reduce(function (sum, p) { return sum + p.amount; }, 0);
    }

    function updateTotals() {
        document.getElementById('sumSubtotal').textContent = peso(subtotal());
        document.getElementById('sumTotal').textContent = peso(total());
        var balance = total() - tendered();
        var balanceEl = document.getElementById('sumBalance');
        balanceEl.textContent = balance > 0 ? 'Balance: ' + peso(balance) : 'Change: ' + peso(-balance);
        balanceEl.classList.toggle('is-settled', balance <= 0);

        document.getElementById('btnCheckout').disabled = cart.length === 0 || balance > 0;
    }

    function renderPayments() {
        var list = document.getElementById('terminalPaymentsList');
        list.innerHTML = payments.map(function (p, i) {
            return '' +
                '<div class="terminal__payment-row">' +
                '<span>' + escapeHtml(p.methodName) + '</span>' +
                '<span>' + peso(p.amount) + '</span>' +
                '<button type="button" class="terminal__remove-btn" data-index="' + i + '" title="Remove"><i class="fa-solid fa-xmark"></i></button>' +
                '</div>';
        }).join('');

        list.querySelectorAll('[data-index]').forEach(function (btn) {
            btn.addEventListener('click', function () {
                payments.splice(parseInt(btn.getAttribute('data-index'), 10), 1);
                renderPayments();
                updateTotals();
            });
        });

        updateTotals();
    }

    // ---- Checkout --------------------------------------------------------

    function resetSale() {
        cart = [];
        payments = [];
        document.getElementById('terminalDiscount').value = '0';
        document.getElementById('terminalTax').value = '0';
        document.getElementById('terminalCustomer').value = '';
        document.getElementById('checkoutError').textContent = '';
        renderCart();
        renderPayments();
        renderGrid();
    }

    function buildReceiptHtml(result) {
        var customerSelect = document.getElementById('terminalCustomer');
        var customerName = customerSelect.selectedIndex > 0 ? customerSelect.options[customerSelect.selectedIndex].text : 'Walk-in customer';

        var rows = cart.map(function (c) {
            return '<tr><td>' + escapeHtml(c.name) + ' &times;' + c.qty + '</td><td class="text-end">' + peso(c.price * c.qty) + '</td></tr>';
        }).join('');

        return '' +
            '<div class="terminal__receipt-header">' +
            '<strong>CloudERP &mdash; POS</strong><br/>' +
            'Invoice: ' + result.invoiceNumber + '<br/>' +
            new Date().toLocaleString() + '<br/>' +
            'Customer: ' + escapeHtml(customerName) +
            '</div>' +
            '<table class="terminal__receipt-table">' + rows + '</table>' +
            '<div class="terminal__receipt-totals">' +
            '<div>Subtotal <span>' + peso(subtotal()) + '</span></div>' +
            '<div>Discount <span>-' + peso(discount()) + '</span></div>' +
            '<div>Tax <span>' + peso(tax()) + '</span></div>' +
            '<div class="terminal__receipt-total-line">Total <span>' + peso(result.totalAmount) + '</span></div>' +
            '<div>Tendered <span>' + peso(result.amountTendered) + '</span></div>' +
            '<div>Change <span>' + peso(result.changeDue) + '</span></div>' +
            '</div>';
    }

    function checkout() {
        var errorEl = document.getElementById('checkoutError');
        errorEl.textContent = '';

        var customerValue = document.getElementById('terminalCustomer').value;

        var payload = {
            // A <select>'s .value is always a string; System.Text.Json
            // won't silently coerce "5" into C#'s int? CustomerID, so
            // this sends a real number (or null for walk-in) instead.
            customerID: customerValue ? parseInt(customerValue, 10) : null,
            discountAmount: discount(),
            taxAmount: tax(),
            items: cart.map(function (c) { return { productID: c.productId, quantity: c.qty }; }),
            payments: payments.map(function (p) { return { paymentMethodID: p.methodId, amount: p.amount, referenceNumber: p.reference || null }; }),
            idempotencyKey: saleKey
        };

        var btn = document.getElementById('btnCheckout');
        btn.disabled = true;

        fetch('/POS/Terminal/Checkout', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'X-CSRF-TOKEN': antiforgeryToken()
            },
            body: JSON.stringify(payload)
        })
            .then(function (res) { return res.json(); })
            .then(function (result) {
                if (!result.success) {
                    errorEl.textContent = result.errorMessage || 'Checkout failed.';
                    updateTotals();
                    return;
                }

                lastReceiptHtml = buildReceiptHtml(result);
                document.getElementById('receiptContent').innerHTML = lastReceiptHtml;
                new window.bootstrap.Modal(document.getElementById('receiptModal')).show();

                // The sale is committed; the next sale needs a fresh key.
                saleKey = newIdempotencyKey();
            })
            .catch(function () {
                errorEl.textContent = 'Something went wrong reaching the server. Try again.';
                updateTotals();
            });
    }

    // ---- Quick-add customer ------------------------------------------

    function quickAddCustomer() {
        var firstName = document.getElementById('newCustomerFirstName').value.trim();
        var lastName = document.getElementById('newCustomerLastName').value.trim();
        var phone = document.getElementById('newCustomerPhone').value.trim();
        var errorEl = document.getElementById('newCustomerError');

        if (!firstName || !lastName) {
            errorEl.textContent = 'First and last name are required.';
            return;
        }

        fetch('/POS/Terminal/QuickAddCustomer', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'X-CSRF-TOKEN': antiforgeryToken()
            },
            body: JSON.stringify({
                firstName: firstName,
                lastName: lastName,
                phone: phone || null,
                idempotencyKey: customerKey
            })
        })
            .then(function (res) { return res.json(); })
            .then(function (result) {
                if (!result.success) {
                    errorEl.textContent = result.errorMessage || 'Could not add customer.';
                    return;
                }

                var select = document.getElementById('terminalCustomer');
                var opt = document.createElement('option');
                opt.value = result.customerId;
                opt.textContent = result.displayName;
                select.appendChild(opt);
                select.value = result.customerId;

                document.getElementById('newCustomerFirstName').value = '';
                document.getElementById('newCustomerLastName').value = '';
                document.getElementById('newCustomerPhone').value = '';
                errorEl.textContent = '';

                // The customer exists now; a later add needs a fresh key.
                customerKey = newIdempotencyKey();

                window.bootstrap.Modal.getOrCreateInstance(document.getElementById('quickAddCustomerModal')).hide();
            })
            .catch(function () {
                errorEl.textContent = 'Something went wrong reaching the server. Try again.';
            });
    }

    // ---- Wire up events --------------------------------------------------

    document.addEventListener('DOMContentLoaded', function () {
        renderGrid();
        renderCart();
        renderPayments();

        document.getElementById('terminalSearch').addEventListener('input', function (e) {
            searchTerm = e.target.value;
            renderGrid();
        });

        document.getElementById('terminalCategories').addEventListener('click', function (e) {
            var pill = e.target.closest('.terminal__category-pill');
            if (!pill) return;
            document.querySelectorAll('.terminal__category-pill').forEach(function (p) { p.classList.remove('is-active'); });
            pill.classList.add('is-active');
            activeCategory = pill.getAttribute('data-category');
            renderGrid();
        });

        document.getElementById('terminalDiscount').addEventListener('input', updateTotals);
        document.getElementById('terminalTax').addEventListener('input', updateTotals);

        document.getElementById('btnAddPayment').addEventListener('click', function () {
            var methodSelect = document.getElementById('paymentMethodSelect');
            var amountInput = document.getElementById('paymentAmountInput');
            var amount = parseFloat(amountInput.value);

            if (!amount || amount <= 0) return;

            payments.push({
                methodId: parseInt(methodSelect.value, 10),
                methodName: methodSelect.options[methodSelect.selectedIndex].text,
                amount: amount
            });

            amountInput.value = '';
            renderPayments();
        });

        document.getElementById('btnCheckout').addEventListener('click', checkout);
        document.getElementById('btnNewSale').addEventListener('click', resetSale);
        document.getElementById('btnSaveCustomer').addEventListener('click', quickAddCustomer);
        document.getElementById('btnStartNewSale').addEventListener('click', function () {
            window.bootstrap.Modal.getOrCreateInstance(document.getElementById('receiptModal')).hide();
            resetSale();
        });
        document.getElementById('btnPrintReceipt').addEventListener('click', function () {
            window.print();
        });
    });
})();
