import { useState } from 'react';
import { Link } from 'react-router-dom';
import { authApi } from '../services/apiClient';
import { useAuth } from '../services/authContext';

export default function ProfilePage() {
  const { user, refreshProfile } = useAuth();
  const [name, setName] = useState(user?.name || '');
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [saving, setSaving] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setMessage('');
    setSaving(true);
    try {
      await authApi.updateProfile({ name });
      await refreshProfile();
      setMessage('Profile updated successfully.');
    } catch (err) {
      setError(err.message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <section className="panel">
      <h1 className="page-title">My Profile</h1>
      <p className="page-subtitle">Update your display name or reset your account password.</p>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      <form className="form-grid" onSubmit={handleSubmit}>
        <div className="form-row">
          <label htmlFor="prof-email">Email</label>
          <input id="prof-email" type="email" value={user?.email || ''} disabled />
        </div>

        <div className="form-row">
          <label htmlFor="prof-role">Role</label>
          <input id="prof-role" type="text" value={user?.role || ''} disabled />
        </div>

        <div className="form-row">
          <label htmlFor="prof-name">Display Name</label>
          <input
            id="prof-name"
            type="text"
            required
            maxLength={120}
            value={name}
            onChange={(e) => setName(e.target.value)}
          />
        </div>

        <div className="actions-row">
          <button type="submit" className="btn-primary" disabled={saving}>
            {saving ? 'Saving...' : 'Update Profile'}
          </button>
          <Link className="btn btn-secondary" to="/reset-password">
            Reset Password
          </Link>
        </div>
      </form>
    </section>
  );
}
