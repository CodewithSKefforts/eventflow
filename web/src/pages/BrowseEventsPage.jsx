import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { eventsApi } from '../services/apiClient';
import { useAuth } from '../services/authContext';
import StatusBadge from '../components/StatusBadge';

export default function BrowseEventsPage() {
  const [events, setEvents] = useState([]);
  const [category, setCategory] = useState('');
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [busyId, setBusyId] = useState('');

  const { user } = useAuth();

  const loadEvents = async (cat = category, q = search) => {
    setLoading(true);
    setError('');
    try {
      const data = await eventsApi.listPublished(cat, q);
      setEvents(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadEvents('', '');
  }, []);

  const handleFilter = (e) => {
    e.preventDefault();
    loadEvents(category, search);
  };

  const handleBook = async (eventId) => {
    setError('');
    setMessage('');
    setBusyId(eventId);
    try {
      const result = await eventsApi.book(eventId);
      setMessage(result.message);
      await loadEvents(category, search);
    } catch (err) {
      setError(err.message);
    } finally {
      setBusyId('');
    }
  };

  return (
    <section className="panel">
      <h1 className="page-title">Published Events</h1>
      <p className="page-subtitle">
        Upcoming conferences, training programmes, workshops, webinars, and hackathons at XYZ Events Pvt Ltd.
      </p>

      <form className="filter-bar" onSubmit={handleFilter}>
        <div className="form-row">
          <label htmlFor="filter-search">Search</label>
          <input
            id="filter-search"
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Title, venue, or keyword"
          />
        </div>

        <div className="form-row">
          <label htmlFor="filter-category">Category</label>
          <select
            id="filter-category"
            value={category}
            onChange={(e) => setCategory(e.target.value)}
          >
            <option value="">All Categories</option>
            <option value="Technical Conference">Technical Conference</option>
            <option value="Workshop">Workshop</option>
            <option value="Internal Training">Internal Training</option>
            <option value="Webinar">Webinar</option>
            <option value="Hackathon">Hackathon</option>
            <option value="Cultural">Cultural</option>
            <option value="General">General</option>
          </select>
        </div>

        <div className="actions-row">
          <button type="submit" className="btn-primary">
            Apply Filters
          </button>
          <button
            type="button"
            className="btn-secondary"
            onClick={() => {
              setCategory('');
              setSearch('');
              loadEvents('', '');
            }}
          >
            Reset
          </button>
        </div>
      </form>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {loading ? (
        <p>Loading published events...</p>
      ) : events.length === 0 ? (
        <p>No published events match the current filter.</p>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Title</th>
                <th>Category</th>
                <th>Date &amp; Time</th>
                <th>Venue</th>
                <th>Seats Remaining</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {events.map((ev) => (
                <tr key={ev.id}>
                  <td>
                    <Link to={`/events/${ev.id}`}>
                      <strong>{ev.title}</strong>
                    </Link>
                  </td>
                  <td>{ev.category}</td>
                  <td>{new Date(ev.date).toLocaleString()}</td>
                  <td>{ev.venue}</td>
                  <td>
                    {ev.seatsRemaining} / {ev.capacity}
                    {ev.seatsRemaining === 0 && ` (Waitlist: ${ev.waitlistCount})`}
                  </td>
                  <td>
                    <StatusBadge status={ev.status} />
                  </td>
                  <td>
                    <div className="actions-row">
                      <Link className="btn btn-secondary" to={`/events/${ev.id}`}>
                        Details
                      </Link>
                      {user?.role === 'Participant' && (
                        <button
                          type="button"
                          className="btn-primary"
                          disabled={busyId === ev.id}
                          onClick={() => handleBook(ev.id)}
                        >
                          {busyId === ev.id
                            ? 'Processing...'
                            : ev.seatsRemaining > 0
                              ? 'Book Seat'
                              : 'Join Waitlist'}
                        </button>
                      )}
                    </div>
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
