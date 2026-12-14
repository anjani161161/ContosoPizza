const byId = (id) => document.getElementById(id);
const money = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 2 });
const state = { pizzas: [], customers: [], menuItems: [], selectedInvoice: null };

const escapeHtml = (value) => String(value ?? '').replace(/[&<>"']/g, (character) => ({
    '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
})[character]);

const showToast = (() => {
    const region = byId('toastRegion');
    return (message, type = 'success') => {
        const toast = document.createElement('div');
        toast.className = `toast ${type}`;
        toast.textContent = message;
        region.append(toast);
        window.setTimeout(() => toast.remove(), 3800);
    };
})();

async function api(url, options = {}) {
    try {
        const response = await fetch(url, options);
        const contentType = response.headers.get('content-type') || '';
        const body = response.status === 204 ? null : contentType.includes('json') ? await response.json() : await response.text();
        if (!response.ok) {
            const problem = body && typeof body === 'object' ? body : {};
            const validationErrors = Object.values(problem.errors || {}).flat().filter(Boolean).join(' ');
            const message = [problem.detail, problem.title, validationErrors].filter(Boolean).join(' — ') || `Request failed (${response.status}).`;
            throw new Error(message);
        }
        return body;
    } catch (error) {
        if (error instanceof TypeError) throw new Error('Could not reach the API. Check that the server is running and retry.');
        throw error;
    }
}

const jsonOptions = (method, body) => ({ method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
const showLoading = (element) => { element.innerHTML = '<div class="loading"><span class="spinner"></span>Loading…</div>'; };
const showError = (element, error, retry) => {
    element.innerHTML = `<div class="error-state"><strong>Could not load data.</strong><div>${escapeHtml(error.message)}</div><button class="button secondary" data-action="retry">Retry</button></div>`;
    element._retry = retry;
};

async function loadInto(element, retry, action) {
    showLoading(element);
    element._retry = retry;
    try { await action(); }
    catch (error) { showError(element, error, retry); }
}

const table = (headers, rows, emptyMessage) => rows.length
    ? `<div class="table-scroll"><table><thead><tr>${headers.map((header) => `<th>${escapeHtml(header)}</th>`).join('')}</tr></thead><tbody>${rows.join('')}</tbody></table></div>`
    : `<div class="empty-state">${escapeHtml(emptyMessage)}</div>`;
const statusBadge = (status) => `<span class="status-badge status-${escapeHtml(String(status || '').toLowerCase())}">${escapeHtml(status || 'Unknown')}</span>`;
const amount = (value) => money.format(Number(value) || 0);

function renderInvoice(invoice, target) {
    const lines = (invoice.lineItems || []).map((line) => `<tr><td>${escapeHtml(line.pizzaName)}</td><td>${amount(line.unitPrice)}</td><td>${Number(line.quantity)}</td><td>${amount(line.amount)}</td></tr>`).join('');
    target.innerHTML = `<div class="invoice-title"><div><strong>ContosoPizza Invoice</strong><div class="muted">${invoice.orderId ? `Order #${Number(invoice.orderId)}` : 'Preview'} · ${escapeHtml(invoice.customer || 'Guest')}</div></div><div>${statusBadge(invoice.status)}</div></div>
        <div class="table-scroll"><table><thead><tr><th>Pizza</th><th>Unit price</th><th>Qty</th><th>Amount</th></tr></thead><tbody>${lines}</tbody></table></div>
        <div class="invoice-totals"><div><span>Subtotal</span><strong>${amount(invoice.subtotal)}</strong></div><div><span>Discount${invoice.discountLabel ? ` (${escapeHtml(invoice.discountLabel)})` : ''}</span><strong>−${amount(invoice.discount)}</strong></div><div><span>Tax (18%)</span><strong>${amount(invoice.tax)}</strong></div><div class="grand-total"><span>Payable</span><strong>${amount(invoice.total)}</strong></div></div>`;
}

function showTab(name) {
    document.querySelectorAll('.tab').forEach((tab) => tab.classList.toggle('active', tab.dataset.tab === name));
    document.querySelectorAll('.tab-panel').forEach((panel) => panel.classList.toggle('active', panel.id === `panel-${name}`));
    const loaders = {
        dashboard: loadDashboard,
        menu: loadMenu,
        inventory: loadInventory,
        'new-order': loadOrderSetup,
        orders: loadOrders,
        customers: loadCustomers,
        reports: loadReports,
        external: () => { if (!byId('externalContent').dataset.loaded) loadExternal(); }
    };
    loaders[name]?.();
}

async function loadDashboard() {
    const element = byId('dashboardContent');
    await loadInto(element, loadDashboard, async () => {
        const dashboard = await api('/api/Dashboard');
        const alerts = dashboard.lowStockAlerts || [];
        element.innerHTML = `<div class="dashboard-cards">
            <div class="metric-card"><span>Total pizzas</span><strong>${Number(dashboard.totalPizzas)}</strong></div>
            <div class="metric-card"><span>Total orders</span><strong>${Number(dashboard.totalOrders)}</strong></div>
            <div class="metric-card"><span>Confirmed revenue</span><strong>${amount(dashboard.totalRevenue)}</strong></div>
            <div class="metric-card"><span>Pending orders</span><strong>${Number(dashboard.pendingOrders)}</strong></div></div>
            <div class="card"><h3>Low-stock alerts (${alerts.length})</h3>${alerts.length ? `<ul class="alert-list">${alerts.map((item) => `<li><span>${escapeHtml(item.name)} ${statusBadge(item.status)}</span><span>${escapeHtml(item.stock)} / ${escapeHtml(item.threshold)}</span></li>`).join('')}</ul>` : '<p class="muted">No ingredients need attention.</p>'}</div>`;
    });
}

function menuQuery() {
    const params = new URLSearchParams();
    const search = byId('menuSearch').value.trim();
    const category = byId('menuCategory').value;
    const size = byId('menuSize').value;
    const availability = byId('menuAvailability').value;
    const minValue = byId('menuMinPrice').value;
    const maxValue = byId('menuMaxPrice').value;
    if (search) params.set('search', search);
    if (category) params.set('category', category);
    if (size) params.set('size', size);
    if (availability) params.set('isAvailable', availability);
    if (minValue !== '') params.set('minPrice', String(Number(minValue)));
    if (maxValue !== '') params.set('maxPrice', String(Number(maxValue)));
    if (byId('menuSort').value) params.set('sortBy', byId('menuSort').value);
    return params.toString();
}

async function loadMenu() {
    const element = byId('menuContent');
    await loadInto(element, loadMenu, async () => {
        const query = menuQuery();
        state.menuItems = await api(`/api/Pizza${query ? `?${query}` : ''}`);
        const categories = [...new Set(state.menuItems.map((pizza) => pizza.category).filter(Boolean))].sort((a, b) => a.localeCompare(b));
        const sizes = [...new Set(state.menuItems.map((pizza) => pizza.size).filter(Boolean))].sort((a, b) => a.localeCompare(b));
        fillOptions(byId('menuCategory'), categories, 'All categories', true);
        fillOptions(byId('menuSize'), sizes, 'All sizes', true);
        element.innerHTML = table(['Name', 'Category', 'Size', 'Price', 'Availability', 'Actions'], state.menuItems.map((pizza) => `<tr><td>${escapeHtml(pizza.name)}</td><td>${escapeHtml(pizza.category)}</td><td>${escapeHtml(pizza.size)}</td><td>${amount(pizza.price)}</td><td>${pizza.isAvailable ? statusBadge('Available') : statusBadge('Unavailable')}</td><td class="actions"><button class="button secondary small" data-action="edit" data-id="${Number(pizza.id)}">Edit</button><button class="button danger small" data-action="delete" data-id="${Number(pizza.id)}">Delete</button></td></tr>`), 'No pizzas found');
    });
}

function fillOptions(select, values, placeholder, preserveValue = false) {
    const previous = preserveValue ? select.value : '';
    select.innerHTML = `<option value="">${escapeHtml(placeholder)}</option>${values.map((value) => `<option value="${escapeHtml(value)}">${escapeHtml(value)}</option>`).join('')}`;
    if (values.includes(previous)) select.value = previous;
}

async function savePizza(event) {
    event.preventDefault();
    const price = Number(byId('pizzaPrice').value);
    if (!Number.isFinite(price) || price < 0) return showToast('Price must be a non-negative number.', 'error');
    const body = {
        name: byId('pizzaName').value.trim(), description: byId('pizzaDescription').value.trim() || null,
        category: byId('pizzaCategoryInput').value.trim() || null, size: byId('pizzaSizeInput').value.trim() || null,
        price, isAvailable: byId('pizzaAvailable').checked
    };
    if (!body.name) return showToast('Pizza name is required.', 'error');
    try {
        const id = byId('pizzaId').value;
        await api(id ? `/api/Pizza/${Number(id)}` : '/api/Pizza', jsonOptions(id ? 'PUT' : 'POST', id ? { id: Number(id), ...body } : body));
        byId('pizzaForm').reset(); byId('pizzaId').value = ''; byId('pizzaAvailable').checked = true; byId('pizzaFormTitle').textContent = 'Add pizza';
        showToast(id ? 'Pizza updated.' : 'Pizza added.'); await loadMenu(); await loadDashboard();
    } catch (error) { showToast(error.message, 'error'); }
}

async function loadInventory() {
    const element = byId('inventoryContent');
    await loadInto(element, loadInventory, async () => {
        const ingredients = await api('/api/Ingredients');
        element.innerHTML = table(['Ingredient', 'Unit', 'Threshold', 'Status', 'Set stock', 'Action'], ingredients.map((item) => `<tr><td>${escapeHtml(item.name)}</td><td>${escapeHtml(item.unit)}</td><td>${escapeHtml(item.lowStockThreshold)}</td><td>${statusBadge(item.stockStatus)}</td><td><input aria-label="New stock for ${escapeHtml(item.name)}" data-stock-input="${Number(item.id)}" type="number" min="0" step="0.01" value="${Number(item.stockQuantity)}" /></td><td><button class="button secondary small" data-action="stock" data-id="${Number(item.id)}">Update</button></td></tr>`), 'No ingredients found');
    });
}

async function addIngredient(event) {
    event.preventDefault();
    const stockQuantity = Number(byId('ingredientStock').value);
    const lowStockThreshold = Number(byId('ingredientThreshold').value);
    if (![stockQuantity, lowStockThreshold].every(Number.isFinite) || stockQuantity < 0 || lowStockThreshold < 0) return showToast('Stock and threshold must be non-negative numbers.', 'error');
    try {
        await api('/api/Ingredients', jsonOptions('POST', { name: byId('ingredientName').value.trim(), unit: byId('ingredientUnit').value.trim(), stockQuantity, lowStockThreshold }));
        byId('ingredientForm').reset(); showToast('Ingredient added.'); await loadInventory(); await loadDashboard();
    } catch (error) { showToast(error.message, 'error'); }
}

async function updateStock(id, container) {
    const input = container.querySelector(`[data-stock-input="${Number(id)}"]`);
    const stockQuantity = Number(input?.value);
    if (!Number.isFinite(stockQuantity) || stockQuantity < 0) return showToast('Stock must be a non-negative number.', 'error');
    try {
        await api(`/api/Ingredients/${Number(id)}/stock`, jsonOptions('PATCH', { stockQuantity }));
        showToast('Stock updated.'); await loadInventory(); await loadDashboard();
    } catch (error) { showToast(error.message, 'error'); }
}

async function loadOrderSetup() {
    const target = byId('orderCustomer');
    const message = byId('orderMessage');
    message.innerHTML = '<div class="loading"><span class="spinner"></span>Loading order options…</div>';
    message._retry = loadOrderSetup;
    try {
        const [pizzas, customers] = await Promise.all([api('/api/Pizza?isAvailable=true'), api('/api/Customers')]);
        state.pizzas = pizzas.filter((pizza) => pizza.isAvailable).sort((a, b) => a.name.localeCompare(b.name));
        state.customers = customers.sort((a, b) => a.name.localeCompare(b.name));
        fillOptions(target, [], 'Guest / enter new customer');
        target.innerHTML = `<option value="">Guest / enter new customer</option>${state.customers.map((customer) => `<option value="${Number(customer.id)}">${escapeHtml(customer.name)} · ${escapeHtml(customer.phone)}</option>`).join('')}`;
        if (!byId('orderLines').children.length) addOrderLine(); else refreshOrderPizzaOptions();
        message.textContent = '';
    } catch (error) {
        message.innerHTML = `<div class="error-state"><strong>Could not load order options.</strong><div>${escapeHtml(error.message)}</div><button class="button secondary" data-action="retry">Retry</button></div>`;
        message._retry = loadOrderSetup;
        showToast(error.message, 'error');
    }
}

function refreshOrderPizzaOptions() {
    const options = state.pizzas.map((pizza) => `<option value="${Number(pizza.id)}">${escapeHtml(pizza.name)} · ${amount(pizza.price)}</option>`).join('');
    byId('orderLines').querySelectorAll('select[data-pizza-select]').forEach((select) => { const selected = select.value; select.innerHTML = `<option value="">Select pizza</option>${options}`; if (state.pizzas.some((pizza) => String(pizza.id) === selected)) select.value = selected; });
}

function addOrderLine() {
    const row = document.createElement('div'); row.className = 'order-line';
    row.innerHTML = `<label>Pizza<select data-pizza-select><option value="">Select pizza</option>${state.pizzas.map((pizza) => `<option value="${Number(pizza.id)}">${escapeHtml(pizza.name)} · ${amount(pizza.price)}</option>`).join('')}</select></label><label>Quantity<input data-quantity type="number" min="1" step="1" value="1" /></label><button class="button danger small remove-line" type="button" data-action="remove-line">Remove</button>`;
    byId('orderLines').append(row); updateClientTotals();
}

function buildOrderRequest() {
    const items = [...byId('orderLines').querySelectorAll('.order-line')].map((row) => {
        const pizzaId = Number(row.querySelector('[data-pizza-select]').value);
        const quantity = Number(row.querySelector('[data-quantity]').value);
        if (!Number.isInteger(quantity) || quantity <= 0 || !Number.isInteger(pizzaId) || pizzaId <= 0) throw new Error('Choose a pizza and enter a positive whole-number quantity on every line.');
        return { pizzaId, quantity };
    }).filter((line) => line.quantity > 0);
    if (!items.length) throw new Error('Add at least one pizza line.');
    const request = { items };
    const customerId = Number(byId('orderCustomer').value);
    const name = byId('orderCustomerName').value.trim();
    const phone = byId('orderCustomerPhone').value.trim();
    const email = byId('orderCustomerEmail').value.trim();
    if (customerId > 0) request.customerId = customerId;
    else if (name || phone || email) {
        if (!name || !/^[0-9]{10,15}$/.test(phone) || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) throw new Error('Enter a customer name, 10–15 digit phone, and valid email, or leave all customer fields blank.');
        request.customer = { name, phone, email };
    }
    const couponCode = byId('orderCoupon').value.trim();
    if (couponCode) request.couponCode = couponCode;
    return request;
}

function updateClientTotals() {
    const totals = [...byId('orderLines').querySelectorAll('.order-line')].map((row) => {
        const pizza = state.pizzas.find((item) => String(item.id) === row.querySelector('[data-pizza-select]').value);
        const quantity = Number(row.querySelector('[data-quantity]').value);
        return { price: Number(pizza?.price) || 0, quantity: Number.isInteger(quantity) && quantity > 0 ? quantity : 0 };
    }).filter((line) => line.quantity > 0).reduce((sum, line) => sum + line.price * line.quantity, 0);
    byId('clientTotals').textContent = `Estimated subtotal: ${amount(totals)} · Coupon and tax are calculated by the server`;
}

async function previewOrder() {
    try {
        const invoice = await api('/api/Orders/preview', jsonOptions('POST', buildOrderRequest()));
        renderInvoice(invoice, byId('invoiceContent')); byId('orderMessage').textContent = ''; showToast('Invoice preview ready.');
    } catch (error) { byId('orderMessage').textContent = error.message; showToast(error.message, 'error'); }
}

async function confirmOrder() {
    try {
        const invoice = await api('/api/Orders', jsonOptions('POST', buildOrderRequest()));
        state.selectedInvoice = invoice; renderInvoice(invoice, byId('invoiceContent')); byId('orderMessage').textContent = '';
        showToast(`Order #${invoice.orderId} confirmed.`); await Promise.all([loadDashboard(), loadInventory(), loadOrders()]);
    } catch (error) { byId('orderMessage').textContent = error.message; showToast(error.message, 'error'); }
}

async function loadOrders() {
    const element = byId('ordersContent');
    await loadInto(element, loadOrders, async () => {
        const status = byId('ordersStatus').value;
        const query = status ? `?status=${encodeURIComponent(status)}` : '';
        const orders = await api(`/api/Orders${query}`);
        element.innerHTML = table(['Order', 'Customer', 'Created', 'Items', 'Total', 'Status', 'Actions'], orders.map((order) => `<tr><td>#${Number(order.id)}</td><td>${escapeHtml(order.customer || 'Guest')}</td><td>${escapeHtml(new Date(order.createdAt).toLocaleString())}</td><td>${Number(order.itemCount)}</td><td>${amount(order.total)}</td><td>${statusBadge(order.status)}</td><td class="actions"><button class="button secondary small" data-action="view" data-id="${Number(order.id)}">Invoice</button>${order.status === 'Confirmed' ? `<button class="button danger small" data-action="cancel" data-id="${Number(order.id)}">Cancel</button>` : ''}</td></tr>`), 'No orders found');
    });
}

async function loadCustomers() {
    const element = byId('customersContent');
    await loadInto(element, loadCustomers, async () => {
        const search = byId('customerSearch').value.trim();
        const customers = await api(`/api/Customers${search ? `?search=${encodeURIComponent(search)}` : ''}`);
        element.innerHTML = table(['Name', 'Phone', 'Email', 'Orders', 'Actions'], customers.map((customer) => `<tr><td>${escapeHtml(customer.name)}</td><td>${escapeHtml(customer.phone)}</td><td>${escapeHtml(customer.email)}</td><td>${customer.orders.length}</td><td class="actions"><button class="button secondary small" data-action="history" data-id="${Number(customer.id)}">History</button><button class="button secondary small" data-action="edit-customer" data-id="${Number(customer.id)}">Edit</button></td></tr>`), 'No customers found');
    });
}

async function saveCustomer(event) {
    event.preventDefault();
    const body = { name: byId('customerName').value.trim(), phone: byId('customerPhone').value.trim(), email: byId('customerEmail').value.trim() };
    if (!/^[0-9]{10,15}$/.test(body.phone)) return showToast('Phone must contain 10 to 15 digits.', 'error');
    if (!body.name || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(body.email)) return showToast('Enter a name and a valid email address.', 'error');
    try {
        const id = byId('customerId').value;
        await api(id ? `/api/Customers/${Number(id)}` : '/api/Customers', jsonOptions(id ? 'PUT' : 'POST', body));
        byId('customerForm').reset(); byId('customerId').value = ''; byId('customerFormTitle').textContent = 'Add customer';
        showToast(id ? 'Customer updated.' : 'Customer added.'); await loadCustomers(); await loadOrderSetup();
    } catch (error) { showToast(error.message, 'error'); }
}

async function loadReports() {
    const element = byId('reportsContent');
    await loadInto(element, loadReports, async () => {
        const date = byId('reportDate').value || new Date().toISOString().slice(0, 10);
        const [daily, popular, summary] = await Promise.all([api(`/api/Reports/daily?date=${encodeURIComponent(date)}`), api('/api/Reports/popular'), api('/api/Reports/summary')]);
        element.innerHTML = `<div class="summary-cards"><div class="metric-card"><span>Orders</span><strong>${Number(summary.orderCount)}</strong></div><div class="metric-card"><span>Confirmed revenue</span><strong>${amount(summary.totalRevenue)}</strong></div><div class="metric-card"><span>Average confirmed order</span><strong>${amount(summary.averageOrderValue)}</strong></div><div class="metric-card"><span>Cancelled orders</span><strong>${Number(summary.cancelledCount)}</strong></div></div>
            <div class="card"><h3>Daily sales · ${escapeHtml(daily.date)}</h3><p>${Number(daily.orders)} confirmed orders · ${amount(daily.revenue)}</p></div>
            <div class="card table-card"><h3 class="report-card-title">Popular pizzas</h3>${table(['Pizza', 'Quantity sold', 'Revenue'], popular.map((item) => `<tr><td>${escapeHtml(item.pizzaName)}</td><td>${Number(item.quantitySold)}</td><td>${amount(item.revenue)}</td></tr>`), 'No confirmed pizza sales yet')}</div>`;
    });
}

async function loadExternal() {
    const element = byId('externalContent');
    await loadInto(element, loadExternal, async () => {
        const response = await api('/api/External/products');
        element.innerHTML = `<p class="muted" style="padding: 0 16px">Sample products from DummyJSON. These are not local pizzas.</p><div class="external-list">${response.products.map((product) => `<article class="external-product"><h3>${escapeHtml(product.title)}</h3><p>${escapeHtml(product.category)} · ${amount(product.price)}</p><p>${escapeHtml(product.description)}</p><small>Sample product #${Number(product.id)} · Rating ${escapeHtml(product.rating)}</small></article>`).join('')}</div>`;
        element.dataset.loaded = 'true';
    });
}

function addDelegated(container, handler) {
    container.addEventListener('click', async (event) => {
        const button = event.target.closest('[data-action]');
        if (!button || !container.contains(button)) return;
        if (button.dataset.action === 'retry') { await container._retry?.(); return; }
        await handler(button.dataset.action, Number(button.dataset.id), button);
    });
}

byId('tabs').addEventListener('click', (event) => {
    const tab = event.target.closest('.tab[data-tab]');
    if (tab) showTab(tab.dataset.tab);
});
addDelegated(byId('orderMessage'), () => {});
addDelegated(byId('orderInvoiceContent'), () => {});
byId('panel-dashboard').addEventListener('click', (event) => { if (event.target.closest('[data-action="refresh-dashboard"]')) loadDashboard(); });
byId('panel-inventory').addEventListener('click', (event) => { if (event.target.closest('[data-action="refresh-inventory"]')) loadInventory(); });
byId('panel-reports').addEventListener('click', (event) => { if (event.target.closest('[data-action="refresh-reports"]')) loadReports(); });
addDelegated(byId('menuContent'), async (action, id) => {
    const pizza = state.menuItems.find((item) => item.id === id);
    if (!pizza) return;
    if (action === 'edit') {
        byId('pizzaId').value = pizza.id; byId('pizzaName').value = pizza.name || ''; byId('pizzaDescription').value = pizza.description || '';
        byId('pizzaCategoryInput').value = pizza.category || ''; byId('pizzaSizeInput').value = pizza.size || ''; byId('pizzaPrice').value = Number(pizza.price);
        byId('pizzaAvailable').checked = pizza.isAvailable; byId('pizzaFormTitle').textContent = 'Edit pizza'; byId('pizzaName').focus();
    } else if (action === 'delete' && window.confirm(`Delete ${pizza.name}? This cannot be undone.`)) {
        try { await api(`/api/Pizza/${id}`, { method: 'DELETE' }); showToast('Pizza deleted.'); await loadMenu(); await loadDashboard(); }
        catch (error) { showToast(error.message, 'error'); }
    }
});
addDelegated(byId('inventoryContent'), async (action, id, button) => {
    if (action === 'stock') await updateStock(id, button.closest('.data-panel'));
});
addDelegated(byId('orderLines'), (action, _id, button) => {
    if (action === 'remove-line') { if (byId('orderLines').children.length > 1) button.closest('.order-line').remove(); else showToast('An order needs at least one line.', 'error'); updateClientTotals(); }
});
addDelegated(byId('ordersContent'), async (action, id) => {
    if (action === 'view') {
        const invoiceContent = byId('orderInvoiceContent');
        const loadInvoice = async () => {
            await loadInto(invoiceContent, loadInvoice, async () => {
                const invoice = await api(`/api/Orders/${id}/invoice`);
                renderInvoice(invoice, invoiceContent);
            });
            byId('orderInvoice').classList.remove('hidden');
            byId('orderInvoice').scrollIntoView({ behavior: 'smooth' });
        };
        await loadInvoice();
    } else if (action === 'cancel' && window.confirm(`Cancel order #${id}? Recipe stock will be restored.`)) {
        try { await api(`/api/Orders/${id}/cancel`, { method: 'POST' }); showToast(`Order #${id} cancelled and stock restored.`); await Promise.all([loadOrders(), loadInventory(), loadDashboard()]); }
        catch (error) { showToast(error.message, 'error'); }
    }
});
addDelegated(byId('customersContent'), async (action, id) => {
    if (action === 'edit-customer' || action === 'history') {
        try {
            const customer = await api(`/api/Customers/${id}`);
            if (action === 'edit-customer') {
                byId('customerId').value = customer.id; byId('customerName').value = customer.name; byId('customerPhone').value = customer.phone;
                byId('customerEmail').value = customer.email; byId('customerFormTitle').textContent = 'Edit customer'; byId('customerName').focus();
            } else {
                byId('customerHistoryContent').innerHTML = table(['Order', 'Date', 'Status', 'Total'], customer.orders.map((order) => `<tr><td>#${Number(order.id)}</td><td>${escapeHtml(new Date(order.createdAt).toLocaleString())}</td><td>${statusBadge(order.status)}</td><td>${amount(order.total)}</td></tr>`), 'No orders for this customer yet');
            }
        } catch (error) { showToast(error.message, 'error'); }
    }
});
addDelegated(byId('reportsContent'), (action) => { if (action === 'retry') loadReports(); });
addDelegated(byId('externalContent'), (action) => { if (action === 'retry') loadExternal(); });

byId('pizzaForm').addEventListener('submit', savePizza);
byId('pizzaForm').addEventListener('reset', () => window.setTimeout(() => { byId('pizzaId').value = ''; byId('pizzaFormTitle').textContent = 'Add pizza'; byId('pizzaAvailable').checked = true; }, 0));
byId('menuApply').addEventListener('click', loadMenu);
byId('menuSearch').addEventListener('keydown', (event) => { if (event.key === 'Enter') loadMenu(); });
byId('ingredientForm').addEventListener('submit', addIngredient);
byId('addOrderLine').addEventListener('click', addOrderLine);
byId('orderLines').addEventListener('input', updateClientTotals);
byId('orderLines').addEventListener('change', updateClientTotals);
byId('orderCustomer').addEventListener('change', () => {
    const selected = state.customers.find((customer) => String(customer.id) === byId('orderCustomer').value);
    byId('orderCustomerName').value = selected?.name || ''; byId('orderCustomerPhone').value = selected?.phone || ''; byId('orderCustomerEmail').value = selected?.email || '';
    byId('orderCustomerName').readOnly = Boolean(selected); byId('orderCustomerPhone').readOnly = Boolean(selected); byId('orderCustomerEmail').readOnly = Boolean(selected);
});
byId('previewOrder').addEventListener('click', previewOrder);
byId('confirmOrder').addEventListener('click', confirmOrder);
byId('ordersApply').addEventListener('click', loadOrders);
byId('customerSearchButton').addEventListener('click', loadCustomers);
byId('customerSearch').addEventListener('keydown', (event) => { if (event.key === 'Enter') loadCustomers(); });
byId('customerForm').addEventListener('submit', saveCustomer);
byId('customerForm').addEventListener('reset', () => window.setTimeout(() => { byId('customerId').value = ''; byId('customerFormTitle').textContent = 'Add customer'; }, 0));
byId('dailyApply').addEventListener('click', loadReports);
byId('loadExternal').addEventListener('click', loadExternal);
byId('printInvoice').addEventListener('click', () => window.print());
byId('orderLines').addEventListener('change', refreshOrderPizzaOptions);
byId('reportDate').value = new Date().toISOString().slice(0, 10);
showTab('dashboard');
