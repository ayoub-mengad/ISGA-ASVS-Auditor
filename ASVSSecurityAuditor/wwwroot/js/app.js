/* ASVS Security Auditor — Application JavaScript */

// ---- Theme Management ----
const THEME_KEY = 'asvs-theme';

function initTheme() {
    const saved = localStorage.getItem(THEME_KEY) || 'g100';
    setTheme(saved);
}

function setTheme(theme) {
    document.documentElement.setAttribute('data-theme', theme);
    const icon = document.getElementById('theme-icon');
    if (icon) icon.innerHTML = theme === 'g100'
        ? '<use href="#ibm-sun"/>'
        : '<use href="#ibm-moon"/>';
    localStorage.setItem(THEME_KEY, theme);
}

function toggleTheme() {
    const current = document.documentElement.getAttribute('data-theme') || 'g100';
    setTheme(current === 'g100' ? 'g10' : 'g100');
}

// ---- Notifications (Toast) ----
function initToasts() {
    document.querySelectorAll('.auto-dismiss').forEach(n => {
        const btn = n.querySelector('.cds--toast-notification__close-button');
        if (btn) btn.addEventListener('click', () => n.remove());
        setTimeout(() => n && n.parentNode && n.remove(), 5000);
    });
}

// ---- User Dropdown ----
function initUserMenu() {
    const btn = document.querySelector('.user-menu-btn');
    const dropdown = document.querySelector('.user-dropdown');
    if (!btn || !dropdown) return;

    btn.addEventListener('click', (e) => {
        e.stopPropagation();
        const isHidden = dropdown.hidden;
        dropdown.hidden = !isHidden;
        btn.setAttribute('aria-expanded', String(isHidden));
    });

    document.addEventListener('click', () => {
        if (dropdown) { dropdown.hidden = true; btn.setAttribute('aria-expanded', 'false'); }
    });
}

// ---- Tab Navigation ----
function initTabs() {
    document.querySelectorAll('[data-tabs]').forEach(container => {
        const buttons = container.querySelectorAll('[data-tab-btn]');
        const panels = container.querySelectorAll('.tab-panel');

        buttons.forEach(btn => {
            btn.addEventListener('click', () => {
                const target = btn.getAttribute('data-tab-btn');
                buttons.forEach(b => b.closest('li')?.classList.remove('cds--tabs__nav-item--selected'));
                panels.forEach(p => p.classList.remove('active'));
                btn.closest('li')?.classList.add('cds--tabs__nav-item--selected');
                container.querySelector(`#tab-${target}`)?.classList.add('active');
            });
        });
    });
}

// ---- File Upload Drag & Drop ----
function initFileUpload() {
    document.querySelectorAll('.file-upload-zone').forEach(zone => {
        const input = zone.querySelector('input[type="file"]');

        zone.addEventListener('click', () => input?.click());
        zone.addEventListener('dragover', e => { e.preventDefault(); zone.classList.add('dragging'); });
        zone.addEventListener('dragleave', () => zone.classList.remove('dragging'));
        zone.addEventListener('drop', e => {
            e.preventDefault();
            zone.classList.remove('dragging');
            if (input && e.dataTransfer?.files.length) {
                input.files = e.dataTransfer.files;
                updateFileLabel(zone, e.dataTransfer.files[0].name);
            }
        });

        input?.addEventListener('change', () => {
            if (input.files?.[0]) updateFileLabel(zone, input.files[0].name);
        });
    });
}

function updateFileLabel(zone, name) {
    const label = zone.querySelector('.file-name-display');
    if (label) label.textContent = name;
}

// ---- CSRF Token Helper ----
function getCsrfToken() {
    return document.querySelector('input[name="__RequestVerificationToken"]')?.value
        || document.querySelector('meta[name="csrf-token"]')?.getAttribute('content')
        || '';
}

// ---- Assessment Status Updates ----
function initAssessmentButtons() {
    document.querySelectorAll('.status-btn').forEach(btn => {
        btn.addEventListener('click', async function () {
            const assessmentId = parseInt(this.dataset.assessmentId);
            const requirementId = parseInt(this.dataset.requirementId);
            const status = this.dataset.status;

            // Update UI immediately
            const group = this.closest('.status-btn-group');
            if (group) {
                group.querySelectorAll('.status-btn').forEach(b => {
                    b.className = b.className.replace(/selected-\w+/g, '').trim();
                });
                this.classList.add(`selected-${status.toLowerCase().replace(/\s+/g, '')}`);
            }

            // Get notes/evidence
            const row = this.closest('tr') || this.closest('[data-req-row]');
            const notes = row?.querySelector('.notes-input')?.value || '';
            const evidence = row?.querySelector('.evidence-input')?.value || '';

            try {
                const response = await fetch('/Assessment/UpdateResult', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': getCsrfToken(),
                        'X-CSRF-TOKEN': getCsrfToken()
                    },
                    body: JSON.stringify({ assessmentId, requirementId, status, notes, evidence })
                });

                if (!response.ok) throw new Error('Update failed');

                // Update row indicator
                const indicator = row?.querySelector('.status-indicator-dot');
                if (indicator) {
                    indicator.className = 'status-dot ' + getStatusColor(status);
                }

                updateProgressBar();
            } catch (err) {
                console.error('Status update failed:', err);
                showToast('Failed to save status. Please try again.', 'error');
            }
        });
    });
}

function getStatusColor(status) {
    const map = { 'Valid': 'green', 'NotValid': 'red', 'NotApplicable': 'gray', 'Pending': 'yellow' };
    return map[status] || 'gray';
}

function updateProgressBar() {
    const total = document.querySelectorAll('.status-btn-group').length;
    const completed = document.querySelectorAll('[class*="selected-"]:not(.selected-pending)').length;
    const pct = total > 0 ? Math.round(completed / total * 100) : 0;

    document.querySelectorAll('.progress-value').forEach(el => el.textContent = pct + '%');
    document.querySelectorAll('.assessment-progress-bar').forEach(bar => bar.style.width = pct + '%');
}

// ---- AI Assistant ----
function initAiAssistant() {
    document.querySelectorAll('[data-ai-explain]').forEach(btn => {
        btn.addEventListener('click', async function () {
            const reqId = this.dataset.aiExplain;
            const panel = document.querySelector(`[data-ai-panel="${reqId}"]`);
            if (!panel) return;

            panel.classList.remove('d-none');
            panel.innerHTML = '<div class="ai-loading"><svg class="ibm-icon ibm-icon-16" aria-hidden="true"><use href="#ibm-bot"/></svg> Analyzing requirement...</div>';

            try {
                const response = await fetch('/Checklist/GetAiExplanation', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': getCsrfToken() },
                    body: JSON.stringify({ requirementId: reqId })
                });
                const data = await response.json();
                panel.innerHTML = `<div class="ai-response">${escapeHtml(data.explanation)}</div>`;
            } catch (err) {
                panel.innerHTML = '<div class="ai-loading" style="color:#fa4d56">Failed to get AI explanation.</div>';
            }
        });
    });

    // Chat widget
    const chatBtn = document.getElementById('ai-chat-submit');
    if (chatBtn) {
        chatBtn.addEventListener('click', async () => {
            const input = document.getElementById('ai-chat-input');
            const output = document.getElementById('ai-chat-output');
            const question = input?.value?.trim();
            if (!question || !output) return;

            const reqId = chatBtn.dataset.contextReqId || '';
            output.innerHTML = '<div class="ai-loading"><svg class="ibm-icon ibm-icon-16" aria-hidden="true"><use href="#ibm-bot"/></svg> Thinking...</div>';

            try {
                const response = await fetch('/Assessment/AskAi', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': getCsrfToken() },
                    body: JSON.stringify({ question, requirementId: reqId })
                });
                const data = await response.json();
                output.innerHTML = `<div class="ai-response">${escapeHtml(data.answer)}</div>`;
            } catch {
                output.innerHTML = '<div class="ai-loading" style="color:#fa4d56">AI unavailable.</div>';
            }
        });
    }
}

// ---- Dashboard Charts ----
function initDashboardCharts() {
    initDonutChart();
    initBarChart();
}

function initDonutChart() {
    const canvas = document.getElementById('statusDonut');
    if (!canvas) return;
    const data = JSON.parse(canvas.dataset.chartData || '[]');
    if (!data.length) return;

    new Chart(canvas, {
        type: 'doughnut',
        data: {
            labels: data.map(d => d.label),
            datasets: [{
                data: data.map(d => d.value),
                backgroundColor: data.map(d => d.color || '#0f62fe'),
                borderWidth: 0,
                hoverOffset: 4
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
                legend: {
                    position: 'right',
                    labels: { color: '#c6c6c6', font: { size: 12, family: 'IBM Plex Sans' }, padding: 12 }
                }
            },
            cutout: '70%'
        }
    });
}

function initBarChart() {
    const canvas = document.getElementById('chapterBar');
    if (!canvas) return;
    const data = JSON.parse(canvas.dataset.chartData || '[]');
    if (!data.length) return;

    new Chart(canvas, {
        type: 'bar',
        data: {
            labels: data.map(d => d.label),
            datasets: [{
                label: 'Requirements',
                data: data.map(d => d.value),
                backgroundColor: '#0f62fe',
                hoverBackgroundColor: '#4589ff'
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: { legend: { display: false } },
            scales: {
                x: { ticks: { color: '#8d8d8d', font: { size: 10 } }, grid: { color: '#393939' } },
                y: { ticks: { color: '#8d8d8d' }, grid: { color: '#393939' } }
            }
        }
    });
}

function initComplianceCharts() {
    document.querySelectorAll('[data-compliance-chart]').forEach(canvas => {
        const rate = parseFloat(canvas.dataset.complianceChart || '0');
        const color = rate >= 80 ? '#24a148' : rate >= 60 ? '#f1c21b' : '#da1e28';
        new Chart(canvas, {
            type: 'doughnut',
            data: {
                datasets: [{
                    data: [rate, 100 - rate],
                    backgroundColor: [color, '#393939'],
                    borderWidth: 0
                }]
            },
            options: {
                responsive: false,
                plugins: { legend: { display: false }, tooltip: { enabled: false } },
                cutout: '75%'
            }
        });
    });
}

// ---- Toast Helper ----
function showToast(message, type = 'success') {
    const toast = document.createElement('div');
    toast.className = `cds--toast-notification cds--toast-notification--${type} auto-dismiss`;
    toast.innerHTML = `
        <div class="cds--toast-notification__details">
            <p class="cds--toast-notification__subtitle">${escapeHtml(message)}</p>
        </div>
        <button class="cds--toast-notification__close-button" aria-label="Dismiss"><svg class="ibm-icon ibm-icon-16" aria-hidden="true"><use href="#ibm-close"/></svg></button>`;
    document.body.appendChild(toast);
    toast.querySelector('.cds--toast-notification__close-button').addEventListener('click', () => toast.remove());
    setTimeout(() => toast.remove(), 4000);
}

function escapeHtml(text) {
    return String(text).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;').replace(/'/g, '&#039;').replace(/\n/g, '<br>');
}

// ---- Search Debounce ----
function initSearch() {
    const searchInput = document.querySelector('[data-search-input]');
    if (!searchInput) return;
    let timer;
    searchInput.addEventListener('input', () => {
        clearTimeout(timer);
        timer = setTimeout(() => {
            const form = searchInput.closest('form');
            if (form) form.submit();
        }, 600);
    });
}

// ---- Init Everything ----
document.addEventListener('DOMContentLoaded', () => {
    initTheme();
    initToasts();
    initUserMenu();
    initTabs();
    initFileUpload();
    initAssessmentButtons();
    initAiAssistant();
    initDashboardCharts();
    initComplianceCharts();
    initSearch();

    const themeToggle = document.getElementById('theme-toggle');
    if (themeToggle) themeToggle.addEventListener('click', toggleTheme);
});
