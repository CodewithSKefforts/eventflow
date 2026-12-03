import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { eventsApi } from '../services/apiClient';
import { useAuth } from '../services/authContext';
import StatusBadge from '../components/StatusBadge';

export default function EventDetailsPage() {
  const { id } = useParams();
  const [ev, setEv] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [booking, setBooking] = useState(false);

  const { user } = useAuth();

  const loadEvent = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await eventsApi.getById(id);
      setEv(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadEvent();
  }, [id]);

  const handleBook = async () => {
    setError('');
    setMessage('');
    setBooking(true);
    try {
      const res = await eventsApi.book(id);
      setMessage(res.message);
      await loadEvent();
    } catch (err) {
      setError(err.message);
    } finally {
      setBooking(false);
    }
  };

  if (loading) {
    return (
      <section className="panel">
        <p>Loading event details...</p>
      </section>
    );
  }

  if (error && !ev) {
    return (
      <section className="panel">
        <div className="alert alert-error">{error}</div>
        <Link to="/">Back to Browse Events</Link>
      </section>
    );
  }

  return (
    <section className="panel">
      <div className="actions-row" style={{ justifyContent: 'space-between', marginBottom: '0.75rem' }}>
        <h1 className="page-title">{ev.title}</h1>
        <StatusBadge status={ev.status} />
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      <p>{ev.description || 'No description provided.'}</p>

      <div className="table-wrap">
        <table>
          <tbody>
            <tr>
              <th>Category</th>
              <td>{ev.category}</td>
            </tr>
            <tr>
              <th>Date &amp; Time</th>
              <td>{new Date(ev.date).toLocaleString()}</td>
            </tr>
            <tr>
              <th>Venue</th>
              <td>{ev.venue}</td>
            </tr>
            <tr>
              <th>Organiser</th>
              <td>{ev.organiserName || 'XYZ Events Team'}</td>
            </tr>
            <tr>
              <th>Capacity</th>
              <td>{ev.capacity}</td>
            </tr>
            <tr>
              <th>Seats Booked</th>
              <td>{ev.seatsBooked}</td>
            </tr>
            <tr>
              <th>Seats Remaining</th>
              <td>{ev.seatsRemaining}</td>
            </tr>
            <tr>
              <th>Waitlist Queue</th>
              <td>{ev.waitlistCount}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <div className="actions-row" style={{ marginTop: '1rem' }}>
        {ev.status === 'Published' && user?.role === 'Participant' && (
          <button type="button" className="btn-primary" disabled={booking} onClick={handleBook}>
            {booking
              ? 'Processing...'
              : ev.seatsRemaining > 0
                ? 'Book One Seat'
                : 'Join Waitlist'}
          </button>
        )}

        {!user && ev.status === 'Published' && (
          <Link className="btn btn-primary" to="/login">
            Sign In to Book Seat
          </Link>
        )}

        {user && user.role !== 'Participant' && (
          <span className="page-subtitle" style={{ margin: 0 }}>
            Note: Only Participant accounts can book event seats.
          </span>
        )}

        <Link className="btn btn-secondary" to="/">
          Back to Events
        </Link>
      </div>
    </section>
  );
}
