import { useEffect, useState } from 'react';
import { usersApi } from '../services/apiClient';

export default function AdminUsersPage() {
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const loadUsers = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await usersApi.list();
      setUsers(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadUsers();
  }, []);

  const handleRoleChange = async (userId, newRole, name) => {
    if (!window.confirm(`Change role for ${name} to ${newRole}?`)) {
      return;
    }
    setError('');
    setMessage('');
    try {
      await usersApi.updateRole(userId, newRole);
      setMessage(`Updated role for ${name} to ${newRole}.`);
      await loadUsers();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <section className="panel">
      <h1 className="page-title">User &amp; Role Administration</h1>
      <p className="page-subtitle">Manage Super Admin, Event Organiser, and Participant accounts.</p>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {loading ? (
        <p>Loading users...</p>
      ) : users.length === 0 ? (
        <p>No users found.</p>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Email</th>
                <th>Current Role</th>
                <th>Joined</th>
                <th>Assign Role</th>
              </tr>
            </thead>
            <tbody>
              {users.map((u) => (
                <tr key={u.id}>
                  <td>{u.name}</td>
                  <td>{u.email}</td>
                  <td>
                    <span className="badge">{u.role}</span>
                  </td>
                  <td>{new Date(u.createdAt).toLocaleDateString()}</td>
                  <td>
                    <select
                      aria-label={`Role for ${u.name}`}
                      value={u.role}
                      onChange={(e) => handleRoleChange(u.id, e.target.value, u.name)}
                    >
                      <option value="Participant">Participant</option>
                      <option value="Organiser">Organiser</option>
                      <option value="SuperAdmin">SuperAdmin</option>
                    </select>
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
