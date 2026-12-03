const API_BASE = import.meta.env.VITE_API_BASE_URL ?? '';
const TOKEN_KEY = 'eventflow_token';
const USER_KEY = 'eventflow_user';

export function getStoredToken() {
  return localStorage.getItem(TOKEN_KEY);
}

export function getStoredUser() {
  const raw = localStorage.getItem(USER_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw);
  } catch {
    return null;
  }
}

export function saveAuthSession(token, user) {
  localStorage.setItem(TOKEN_KEY, token);
  localStorage.setItem(USER_KEY, JSON.stringify(user));
}

export function clearAuthSession() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
}

async function request(path, options = {}) {
  const token = getStoredToken();
  const headers = {
    'Content-Type': 'application/json',
    ...(options.headers || {})
  };

  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }

  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers
  });

  const text = await response.text();
  let data = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = { message: text };
    }
  }

  if (!response.ok) {
    const message =
      data?.error ||
      data?.message ||
      data?.title ||
      (data?.errors ? Object.values(data.errors).flat().join(' ') : null) ||
      `Request failed with status ${response.status}`;
    throw new Error(message);
  }

  return data;
}

export const authApi = {
  register: (payload) => request('/api/auth/register', { method: 'POST', body: JSON.stringify(payload) }),
  login: (payload) => request('/api/auth/login', { method: 'POST', body: JSON.stringify(payload) }),
  forgotPassword: (payload) => request('/api/auth/forgot-password', { method: 'POST', body: JSON.stringify(payload) }),
  resetPassword: (payload) => request('/api/auth/reset-password', { method: 'POST', body: JSON.stringify(payload) }),
  getProfile: () => request('/api/me'),
  updateProfile: (payload) => request('/api/me', { method: 'PUT', body: JSON.stringify(payload) })
};

export const eventsApi = {
  listPublished: (category = '', search = '') => {
    const params = new URLSearchParams();
    if (category) params.set('category', category);
    if (search) params.set('search', search);
    const query = params.toString();
    return request(`/api/events${query ? `?${query}` : ''}`);
  },
  listManaged: () => request('/api/events/manage'),
  getById: (id) => request(`/api/events/${id}`),
  create: (payload) => request('/api/events', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id, payload) => request(`/api/events/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  publish: (id) => request(`/api/events/${id}/publish`, { method: 'POST' }),
  cancel: (id) => request(`/api/events/${id}/cancel`, { method: 'POST' }),
  remove: (id) => request(`/api/events/${id}`, { method: 'DELETE' }),
  book: (id) => request(`/api/events/${id}/bookings`, { method: 'POST' }),
  getParticipants: (id) => request(`/api/events/${id}/bookings`)
};

export const bookingsApi = {
  myBookings: () => request('/api/me/bookings'),
  cancelBooking: (id) => request(`/api/bookings/${id}`, { method: 'DELETE' }),
  cancelWaitlist: (id) => request(`/api/waitlist/${id}`, { method: 'DELETE' }),
  updateAttendance: (id, attendanceStatus) =>
    request(`/api/bookings/${id}/attendance`, {
      method: 'PUT',
      body: JSON.stringify({ attendanceStatus })
    })
};

export const usersApi = {
  list: () => request('/api/users'),
  updateRole: (id, role) =>
    request(`/api/users/${id}/role`, {
      method: 'PUT',
      body: JSON.stringify({ role })
    })
};

export const reportsApi = {
  summary: () => request('/api/reports/summary'),
  attendance: (eventId = '') => {
    const query = eventId ? `?eventId=${encodeURIComponent(eventId)}` : '';
    return request(`/api/reports/attendance${query}`);
  }
};

export const notificationsApi = {
  list: () => request('/api/notifications'),
  markRead: (id) => request(`/api/notifications/${id}/read`, { method: 'POST' })
};
