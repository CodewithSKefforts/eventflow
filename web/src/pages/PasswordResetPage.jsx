import { useState } from 'react';
import { Link } from 'react-router-dom';
import { authApi } from '../services/apiClient';
import { useAuth } from '../services/authContext';

export default function PasswordResetPage() {
  const { user } = useAuth();
  const [email, setEmail] = useState(user?.email || '');
  const [token, setToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const handleRequestToken = async (e) => {
    e.preventDefault();
    setError('');
    setMessage('');
    try {
      const res = await authApi.forgotPassword({ email });
      setMessage(res.message);
      if (res.resetToken) {
        setToken(res.resetToken);
      }
    } catch (err) {
      setError(err.message);
    }
  };

  const handleResetPassword = async (e) => {
    e.preventDefault();
    setError('');
    setMessage('');
    try {
      const res = await authApi.resetPassword({ email, token, newPassword });
      setMessage(res.message || 'Password reset complete. You may now sign in.');
      setNewPassword('');
      setToken('');
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div>
      <section className="panel">
        <h1 className="page-title">Password Reset</h1>
        <p className="page-subtitle">
          Step 1: Request an ASP.NET Identity reset token. Step 2: Apply the token to set a new password.
        </p>

        {error && <div className="alert alert-error">{error}</div>}
        {message && <div className="alert alert-info">{message}</div>}

        <form className="form-grid" onSubmit={handleRequestToken}>
          <div className="form-row">
            <label htmlFor="reset-email">Account Email</label>
            <input
              id="reset-email"
              type="email"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </div>

          <div className="actions-row">
            <button type="submit" className="btn-secondary">
              Request Reset Token
            </button>
          </div>
        </form>
      </section>

      <section className="panel">
        <h2 className="page-title" style={{ fontSize: '1.25rem' }}>
          Complete Password Reset
        </h2>

        <form className="form-grid" onSubmit={handleResetPassword}>
          <div className="form-row">
            <label htmlFor="reset-token">Reset Token</label>
            <input
              id="reset-token"
              type="text"
              required
              value={token}
              onChange={(e) => setToken(e.target.value)}
              placeholder="Paste generated reset token"
            />
          </div>

          <div className="form-row">
            <label htmlFor="reset-new-password">New Password (minimum 6 characters, include a digit)</label>
            <input
              id="reset-new-password"
              type="password"
              required
              minLength={6}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
            />
          </div>

          <div className="actions-row">
            <button type="submit" className="btn-primary">
              Reset Password
            </button>
            <Link to="/login">Back to Login</Link>
          </div>
        </form>
      </section>
    </div>
  );
}
