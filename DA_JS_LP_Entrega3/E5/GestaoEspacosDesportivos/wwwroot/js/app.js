// ==============================================================================
// GESTÃO DE RESERVAS DE ESPAÇOS DESPORTIVOS - POO (Entrega 3)
// Controlador de Frontend e Integração com ASP.NET Core Web API
// ==============================================================================

const API_BASE = '/api';

// --- GESTÃO DE SESSÃO LOCAL ---
function getCurrentUser() {
  const data = localStorage.getItem('poo_user');
  if (!data) return null;
  try {
    return JSON.parse(data);
  } catch {
    return null;
  }
}

function setCurrentUser(user) {
  if (user) {
    localStorage.setItem('poo_user', JSON.stringify(user));
  } else {
    localStorage.removeItem('poo_user');
  }
  updateNavUser();
}

function logout() {
  fetch(`${API_BASE}/auth/logout`, { method: 'POST' }).finally(() => {
    setCurrentUser(null);
    showAlert('Sessão terminada.', 'info');
    setTimeout(() => {
      window.location.href = 'index.html';
    }, 600);
  });
}

// --- ATUALIZAÇÃO DA NAVEGAÇÃO SUPERIOR ---
function updateNavUser() {
  const user = getCurrentUser();
  const userPill = document.querySelector('.user-pill');
  const mainNav = document.querySelector('.main-nav');

  if (userPill) {
    if (user) {
      userPill.innerHTML = `
        <div class="avatar-circle">${getInitials(user.nome)}</div>
        <span>${user.nome} (${user.perfil === 'Administrador' ? 'Admin' : 'Sócio'})</span>
      `;
      userPill.href = 'perfil.html';
    } else {
      userPill.innerHTML = `
        <div class="avatar-circle">?</div>
        <span>Entrar / Registar</span>
      `;
      userPill.href = 'login_registo.html';
    }
  }

  // Links de administrador
  const adminLinks = document.querySelectorAll('.nav-admin-only');
  adminLinks.forEach(link => {
    link.style.display = (user && user.podeGerir) ? 'inline-block' : 'none';
  });
}

function getInitials(name) {
  if (!name) return 'U';
  const parts = name.trim().split(' ');
  if (parts.length === 1) return parts[0].substring(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

// --- NOTIFICAÇÕES VISUAIS ---
function showAlert(msg, type = 'success') {
  const alertBox = document.createElement('div');
  alertBox.className = `custom-alert alert-${type}`;
  alertBox.style.position = 'fixed';
  alertBox.style.top = '20px';
  alertBox.style.right = '20px';
  alertBox.style.padding = '14px 20px';
  alertBox.style.borderRadius = '8px';
  alertBox.style.boxShadow = '0 10px 25px rgba(0,0,0,0.15)';
  alertBox.style.zIndex = '99999';
  alertBox.style.fontWeight = '500';
  alertBox.style.fontSize = '0.95rem';
  alertBox.style.transition = 'all 0.3s ease';

  if (type === 'success') {
    alertBox.style.backgroundColor = '#10b981';
    alertBox.style.color = '#fff';
    alertBox.innerHTML = `✅ ${msg}`;
  } else if (type === 'error' || type === 'conflict') {
    alertBox.style.backgroundColor = '#ef4444';
    alertBox.style.color = '#fff';
    alertBox.innerHTML = `❌ ${msg}`;
  } else {
    alertBox.style.backgroundColor = '#2563eb';
    alertBox.style.color = '#fff';
    alertBox.innerHTML = `ℹ️ ${msg}`;
  }

  document.body.appendChild(alertBox);
  setTimeout(() => {
    alertBox.style.opacity = '0';
    alertBox.style.transform = 'translateY(-10px)';
    setTimeout(() => alertBox.remove(), 300);
  }, 4000);
}

// --- MODAIS ---
function openModal(id) {
  const m = document.getElementById(id);
  if (m) m.classList.add('open');
}

function closeModal(id) {
  const m = document.getElementById(id);
  if (m) m.classList.remove('open');
}

window.addEventListener('click', (e) => {
  if (e.target.classList.contains('modal-overlay')) {
    e.target.classList.remove('open');
  }
});

// --- ALTERNAR LOGIN / REGISTO ---
function switchAuthTab(mode) {
  const loginBox = document.getElementById('login-box');
  const regBox = document.getElementById('register-box');
  const tabLogin = document.getElementById('tab-login');
  const tabReg = document.getElementById('tab-register');

  if (mode === 'login') {
    if (loginBox) loginBox.style.display = 'block';
    if (regBox) regBox.style.display = 'none';
    if (tabLogin) tabLogin.className = 'btn btn-primary btn-sm';
    if (tabReg) tabReg.className = 'btn btn-secondary btn-sm';
  } else {
    if (loginBox) loginBox.style.display = 'none';
    if (regBox) regBox.style.display = 'block';
    if (tabLogin) tabLogin.className = 'btn btn-secondary btn-sm';
    if (tabReg) tabReg.className = 'btn btn-primary btn-sm';
  }
}

// Inicializar na carga da página
document.addEventListener('DOMContentLoaded', () => {
  updateNavUser();
});
