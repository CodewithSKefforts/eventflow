import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { bookingsApi, eventsApi } from '../services/apiClient';
import StatusBadge from '../components/StatusBadge';

export default function EventParticipantsPage() {
  const { id } = useParams();
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const loadParticipants = async () => {
    setLoading(true);
    setError('');
    try {
      const res = await eventsApi.getParticipants(id);
      setData(res);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadParticipants();
  }, [id]);

  const handleAttendanceChange = async (bookingId, status) => {
    setError('');
    setMessage('');
    try {
      await bookingsApi.updateAttendance(bookingId, status);
      setMessage('Attendance status updated.');
      await loadParticipants();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleCancelParticipantBooking = async (bookingId, name) => {
    if (!window.confirm(`Cancel booking for ${name}?`)) {
      return;
    }
    setError('');
    setMessage('');
    try {
      await bookingsApi.cancelBooking(bookingId);
      setMessage(`Booking for ${name} cancelled.`);
      await loadParticipants();
    } catch (err) {
      setError(err.message);
    }
  };

  if (loading) {
    return (
      <section className="panel">
        <p>Loading participant list...</p>
      </section>
    );
  }

  if (error && !data) {
    return (
      <section className="panel">
        <div className="alert alert-error">{error}</div>
        <Link to="/organiser/events">Back to Managed Events</Link>
      </section>
    );
  }

  return (
    <div>
      <section className="panel">
        <div className="actions-row" style={{ justifyContent: 'space-between' }}>
          <div>
            <h1 className="page-title">Participants — {data.eventTitle}</h1>
            <p className="page-subtitle">
              Confirmed Seats: {data.seatsBooked} / {data.capacity}
            </p>
          </div>
          <Link className="btn btn-secondary" to="/organiser/events">
            Back to Managed Events
          </Link>
        </div>

        {error && <div className="alert alert-error">{error}</div>}
        {message && <div className="alert alert-success">{message}</div>}

        {data.bookings.length === 0 ? (
          <p>No bookings recorded for this event yet.</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Participant Name</th>
                  <th>Email</th>
                  <th>Booking Date</th>
                  <th>Booking Status</th>
                  <th>Attendance</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {data.bookings.map((b) => (
                  <tr key={b.id}>
                    <td>{b.participantName}</td>
                    <td>{b.participantEmail}</td>
                    <td>{new Date(b.createdAt).toLocaleString()}</td>
                    <td>
                      <StatusBadge status={b.status} />
                    </td>
                    <td>
                      {b.status === 'Active' ? (
                        <select
                          aria-label={`Attendance for ${b.participantName}`}
                          value={b.attendanceStatus}
                          onChange={(e) => handleAttendanceChange(b.id, e.target.value)}
                        >
                          <option value="Pending">Pending</option>
                          <option value="Attended">Attended</option>
                          <option value="Absent">Absent</option>
                        </select>
                      ) : (
                        <StatusBadge status={b.attendanceStatus} />
                      )}
                    </td>
                    <td>
                      {b.status === 'Active' ? (
                        <button
                          type="button"
                          className="btn-danger"
                          onClick={() => handleCancelParticipantBooking(b.id, b.participantName)}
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
          Waitlist Queue
        </h2>
        {data.waitlistEntries.length === 0 ? (
          <p>No participants currently waiting.</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Participant Name</th>
                  <th>Email</th>
                  <th>Status</th>
                  <th>Joined At</th>
                </tr>
              </thead>
              <tbody>
                {data.waitlistEntries.map((w) => (
                  <tr key={w.id}>
                    <td>{w.participantName}</td>
                    <td>{w.participantEmail}</td>
                    <td>
                      <StatusBadge status={w.status} />
                    </td>
                    <td>{new Date(w.createdAt).toLocaleString()}</td>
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
