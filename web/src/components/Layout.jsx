import { NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../services/authContext';

export default function Layout({ children }) {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  const isOrganiserOrAdmin = user && (user.role === 'Organiser' || user.role === 'SuperAdmin');
  const isSuperAdmin = user && user.role === 'SuperAdmin';

  return (
    <div>
      <header className="site-header">
        <div className="header-inner">
          <div className="brand">
            <NavLink to="/">EventFlow</NavLink>
            <small>XYZ Events Pvt Ltd</small>
          </div>

          <nav className="nav-links" aria-label="Main navigation">
            <NavLink to="/" end>
              Browse Events
            </NavLink>

            {user && (
              <>
                <NavLink to="/my-bookings">My Bookings</NavLink>
                <NavLink to="/notifications">Notifications</NavLink>
              </>
            )}

            {isOrganiserOrAdmin && (
              <>
                <NavLink to="/organiser/events">Manage Events</NavLink>
                <NavLink to="/dashboard">Dashboard &amp; Reports</NavLink>
              </>
            )}

            {isSuperAdmin && <NavLink to="/admin/users">Admin Users</NavLink>}

            {user && <NavLink to="/profile">Profile</NavLink>}
          </nav>

          <div className="user-bar">
            {user ? (
              <>
                <span>
                  {user.name} (<strong>{user.role}</strong>)
                </span>
                <button type="button" className="btn-secondary" onClick={handleLogout}>
                  Logout
                </button>
              </>
            ) : (
              <>
                <NavLink to="/login">Login</NavLink>
                <NavLink to="/register">Register</NavLink>
              </>
            )}
          </div>
        </div>
      </header>

      <main className="container">{children}</main>

      <footer className="site-footer">
        EventFlow Event Management System — XYZ Events Pvt Ltd
      </footer>
    </div>
  );
}
