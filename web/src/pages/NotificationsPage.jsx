import { useEffect, useState } from 'react';
import { notificationsApi } from '../services/apiClient';

export default function NotificationsPage() {
  const [notifications, setNotifications] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadNotifications = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await notificationsApi.list();
      setNotifications(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadNotifications();
  }, []);

  const handleMarkRead = async (id) => {
    setError('');
    try {
      await notificationsApi.markRead(id);
      await loadNotifications();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <section className="panel">
      <h1 className="page-title">Notifications</h1>
      <p className="page-subtitle">
        In-application booking confirmations, event reminders, waitlist promotions, and cancellation alerts.
      </p>

      {error && <div className="alert alert-error">{error}</div>}

      {loading ? (
        <p>Loading notifications...</p>
      ) : notifications.length === 0 ? (
        <p>No notifications yet.</p>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Type</th>
                <th>Message</th>
                <th>Created At</th>
                <th>Status</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {notifications.map((n) => (
                <tr key={n.id}>
                  <td>
                    <span className="badge">{n.type}</span>
                  </td>
                  <td>{n.message}</td>
                  <td>{new Date(n.createdAt).toLocaleString()}</td>
                  <td>{n.readAt ? `Read (${new Date(n.readAt).toLocaleString()})` : 'Unread'}</td>
                  <td>
                    {!n.readAt ? (
                      <button
                        type="button"
                        className="btn-secondary"
                        onClick={() => handleMarkRead(n.id)}
                      >
                        Mark Read
                      </button>
                    ) : (
                      '—'
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
