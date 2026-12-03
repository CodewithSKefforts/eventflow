import { Navigate } from 'react-router-dom';
import { useAuth } from '../services/authContext';

export default function ProtectedRoute({ roles, children }) {
  const { token, user } = useAuth();

  if (!token || !user) {
    return <Navigate to="/login" replace />;
  }

  if (roles && roles.length > 0 && !roles.includes(user.role)) {
    return (
      <section className="panel">
        <h1 className="page-title">Access Denied</h1>
        <p className="alert alert-error">
          Your account role ({user.role}) does not have permission to access this page.
        </p>
      </section>
    );
  }

  return children;
}
