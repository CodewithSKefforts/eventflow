import { useEffect, useState } from 'react';
import { reportsApi } from '../services/apiClient';
import { useAuth } from '../services/authContext';
import StatusBadge from '../components/StatusBadge';

export default function DashboardPage() {
  const [summary, setSummary] = useState(null);
  const [attendance, setAttendance] = useState([]);
  const [selectedEventId, setSelectedEventId] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const { user } = useAuth();

  const loadReports = async (eventFilter = '') => {
    setLoading(true);
    setError('');
    try {
      const [summaryData, attendanceData] = await Promise.all([
        reportsApi.summary(),
        reportsApi.attendance(eventFilter)
      ]);
      setSummary(summaryData);
      setAttendance(attendanceData);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadReports('');
  }, []);

  const handleFilterChange = async (eventId) => {
    setSelectedEventId(eventId);
    try {
      const attendanceData = await reportsApi.attendance(eventId);
      setAttendance(attendanceData);
    } catch (err) {
      setError(err.message);
    }
  };

  if (loading) {
    return (
      <section className="panel">
        <p>Loading dashboard and reports...</p>
      </section>
    );
  }

  return (
    <div>
      <section className="panel">
        <h1 className="page-title">Dashboard &amp; Reports</h1>
        <p className="page-subtitle">
          {user?.role === 'SuperAdmin'
            ? 'Organisation-wide metrics across all events and users.'
            : 'Event metrics and attendance filtered to events you manage.'}
        </p>

        {error && <div className="alert alert-error">{error}</div>}

        {summary && (
          <div className="grid-cards">
            <div className="stat-card">
              <div className="stat-label">
                {user?.role === 'SuperAdmin' ? 'Total Users' : 'Active Participants'}
              </div>
              <div className="stat-value">{summary.totalUsers}</div>
            </div>
            <div className="stat-card">
              <div className="stat-label">Total Events</div>
              <div className="stat-value">{summary.totalEvents}</div>
            </div>
            <div className="stat-card">
              <div className="stat-label">Published Events</div>
              <div className="stat-value">{summary.publishedEvents}</div>
            </div>
            <div className="stat-card">
              <div className="stat-label">Total Active Bookings</div>
              <div className="stat-value">{summary.totalActiveBookings}</div>
            </div>
            <div className="stat-card">
              <div className="stat-label">Total Waitlisted</div>
              <div className="stat-value">{summary.totalWaitlisted}</div>
            </div>
          </div>
        )}
      </section>

      <section className="panel">
        <h2 className="page-title" style={{ fontSize: '1.25rem' }}>
          Per-Event Capacity Report
        </h2>
        {!summary || summary.events.length === 0 ? (
          <p>No event report rows available.</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Event Name</th>
                  <th>Category</th>
                  <th>Date</th>
                  <th>Status</th>
                  <th>Seats Booked</th>
                  <th>Capacity</th>
                  <th>Seats Remaining</th>
                  <th>Waitlisted</th>
                  <th>Attended</th>
                </tr>
              </thead>
              <tbody>
                {summary.events.map((row) => (
                  <tr key={row.eventId}>
                    <td>{row.title}</td>
                    <td>{row.category}</td>
                    <td>{new Date(row.date).toLocaleDateString()}</td>
                    <td>
                      <StatusBadge status={row.status} />
                    </td>
                    <td>{row.seatsBooked}</td>
                    <td>{row.capacity}</td>
                    <td>{row.seatsRemaining}</td>
                    <td>{row.waitlistCount}</td>
                    <td>{row.attendedCount}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <section className="panel">
        <div className="filter-bar" style={{ justifyContent: 'space-between' }}>
          <h2 className="page-title" style={{ fontSize: '1.25rem', margin: 0 }}>
            Attendance Report
          </h2>
          {summary && summary.events.length > 0 && (
            <div className="form-row">
              <label htmlFor="att-event-filter">Filter by Event</label>
              <select
                id="att-event-filter"
                value={selectedEventId}
                onChange={(e) => handleFilterChange(e.target.value)}
              >
                <option value="">All Managed Events</option>
                {summary.events.map((ev) => (
                  <option key={ev.eventId} value={ev.eventId}>
                    {ev.title}
                  </option>
                ))}
              </select>
            </div>
          )}
        </div>

        {attendance.length === 0 ? (
          <p>No attendance records match the selected filter.</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Event</th>
                  <th>Event Date</th>
                  <th>Participant</th>
                  <th>Email</th>
                  <th>Booking Status</th>
                  <th>Attendance Status</th>
                  <th>Booked At</th>
                </tr>
              </thead>
              <tbody>
                {attendance.map((row) => (
                  <tr key={row.bookingId}>
                    <td>{row.eventTitle}</td>
                    <td>{new Date(row.eventDate).toLocaleDateString()}</td>
                    <td>{row.participantName}</td>
                    <td>{row.participantEmail}</td>
                    <td>
                      <StatusBadge status={row.bookingStatus} />
                    </td>
                    <td>
                      <StatusBadge status={row.attendanceStatus} />
                    </td>
                    <td>{new Date(row.bookedAt).toLocaleString()}</td>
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
