import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { bookingsApi } from '../services/apiClient';
import StatusBadge from '../components/StatusBadge';

export default function MyBookingsPage() {
  const [data, setData] = useState({ bookings: [], waitlistEntries: [] });
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const loadBookings = async () => {
    setLoading(true);
    setError('');
    try {
      const res = await bookingsApi.myBookings();
      setData(res);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadBookings();
  }, []);

  const handleCancelBooking = async (bookingId, eventTitle) => {
    if (!window.confirm(`Cancel your booking for "${eventTitle}"?`)) {
      return;
    }
    setError('');
    setMessage('');
    try {
      await bookingsApi.cancelBooking(bookingId);
      setMessage(`Booking for "${eventTitle}" cancelled and seat released.`);
      await loadBookings();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleCancelWaitlist = async (waitlistId, eventTitle) => {
    if (!window.confirm(`Leave the waitlist for "${eventTitle}"?`)) {
      return;
    }
    setError('');
    setMessage('');
    try {
      await bookingsApi.cancelWaitlist(waitlistId);
      setMessage(`Removed from waitlist for "${eventTitle}".`);
      await loadBookings();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div>
      <section className="panel">
        <h1 className="page-title">My Bookings</h1>
        <p className="page-subtitle">Your active and cancelled event registrations.</p>

        {error && <div className="alert alert-error">{error}</div>}
        {message && <div className="alert alert-success">{message}</div>}

        {loading ? (
          <p>Loading booking history...</p>
        ) : data.bookings.length === 0 ? (
          <p>You have no bookings yet.</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Event</th>
                  <th>Date &amp; Time</th>
                  <th>Venue</th>
                  <th>Status</th>
                  <th>Attendance</th>
                  <th>Booked At</th>
                  <th>Cancelled At</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {data.bookings.map((b) => (
                  <tr key={b.id}>
                    <td>
                      <Link to={`/events/${b.eventId}`}>{b.eventTitle}</Link>
                    </td>
                    <td>{new Date(b.eventDate).toLocaleString()}</td>
                    <td>{b.eventVenue}</td>
                    <td>
                      <StatusBadge status={b.status} />
                    </td>
                    <td>
                      <StatusBadge status={b.attendanceStatus} />
                    </td>
                    <td>{new Date(b.createdAt).toLocaleString()}</td>
                    <td>{b.cancelledAt ? new Date(b.cancelledAt).toLocaleString() : '—'}</td>
                    <td>
                      {b.status === 'Active' ? (
                        <button
                          type="button"
                          className="btn-danger"
                          onClick={() => handleCancelBooking(b.id, b.eventTitle)}
                        >
                          Cancel Booking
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

      <section className="panel">
        <h2 className="page-title" style={{ fontSize: '1.25rem' }}>
          Waitlist History
        </h2>
        {loading ? (
          <p>Loading waitlist entries...</p>
        ) : data.waitlistEntries.length === 0 ? (
          <p>You have no waitlist entries.</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Event</th>
                  <th>Date &amp; Time</th>
                  <th>Venue</th>
                  <th>Status</th>
                  <th>Joined At</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {data.waitlistEntries.map((w) => (
                  <tr key={w.id}>
                    <td>
                      <Link to={`/events/${w.eventId}`}>{w.eventTitle}</Link>
                    </td>
                    <td>{new Date(w.eventDate).toLocaleString()}</td>
                    <td>{w.eventVenue}</td>
                    <td>
                      <StatusBadge status={w.status} />
                    </td>
                    <td>{new Date(w.createdAt).toLocaleString()}</td>
                    <td>
                      {w.status === 'Waiting' ? (
                        <button
                          type="button"
                          className="btn-secondary"
                          onClick={() => handleCancelWaitlist(w.id, w.eventTitle)}
                        >
                          Leave Waitlist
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
    </div>
  );
}
