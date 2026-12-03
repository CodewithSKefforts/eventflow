import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { eventsApi } from '../services/apiClient';
import StatusBadge from '../components/StatusBadge';

const EMPTY_FORM = {
  title: '',
  description: '',
  category: 'Workshop',
  date: '',
  venue: '',
  capacity: 30
};

function toDateTimeLocalInput(isoString) {
  if (!isoString) return '';
  const d = new Date(isoString);
  const pad = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export default function OrganiserEventsPage() {
  const [events, setEvents] = useState([]);
  const [form, setForm] = useState(EMPTY_FORM);
  const [editingId, setEditingId] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const loadManaged = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await eventsApi.listManaged();
      setEvents(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadManaged();
  }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setMessage('');

    const payload = {
      title: form.title,
      description: form.description,
      category: form.category,
      date: new Date(form.date).toISOString(),
      venue: form.venue,
      capacity: Number(form.capacity)
    };

    try {
      if (editingId) {
        await eventsApi.update(editingId, payload);
        setMessage('Event updated successfully.');
      } else {
        await eventsApi.create(payload);
        setMessage('Draft event created successfully.');
      }
      setForm(EMPTY_FORM);
      setEditingId(null);
      await loadManaged();
    } catch (err) {
      setError(err.message);
    }
  };

  const startEdit = (ev) => {
    setEditingId(ev.id);
    setForm({
      title: ev.title,
      description: ev.description || '',
      category: ev.category || 'General',
      date: toDateTimeLocalInput(ev.date),
      venue: ev.venue,
      capacity: ev.capacity
    });
    setMessage('');
    setError('');
  };

  const handlePublish = async (ev) => {
    setError('');
    setMessage('');
    try {
      await eventsApi.publish(ev.id);
      setMessage(`Event "${ev.title}" is now Published.`);
      await loadManaged();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleCancel = async (ev) => {
    if (!window.confirm(`Cancel event "${ev.title}"? Active participants will be notified.`)) {
      return;
    }
    setError('');
    setMessage('');
    try {
      await eventsApi.cancel(ev.id);
      setMessage(`Event "${ev.title}" has been cancelled.`);
      await loadManaged();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleDelete = async (ev) => {
    if (!window.confirm(`Permanently delete "${ev.title}"?`)) {
      return;
    }
    setError('');
    setMessage('');
    try {
      await eventsApi.remove(ev.id);
      setMessage(`Event "${ev.title}" deleted.`);
      await loadManaged();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div>
      <section className="panel">
        <h1 className="page-title">{editingId ? 'Edit Event' : 'Create New Event'}</h1>
        <p className="page-subtitle">
          New events start in Draft status and become visible to participants once published.
        </p>

        {error && <div className="alert alert-error">{error}</div>}
        {message && <div className="alert alert-success">{message}</div>}

        <form className="form-grid" onSubmit={handleSubmit}>
          <div className="form-row">
            <label htmlFor="ev-title">Event Title</label>
            <input
              id="ev-title"
              type="text"
              required
              maxLength={150}
              value={form.title}
              onChange={(e) => setForm({ ...form, title: e.target.value })}
            />
          </div>

          <div className="form-row">
            <label htmlFor="ev-category">Category</label>
            <select
              id="ev-category"
              value={form.category}
              onChange={(e) => setForm({ ...form, category: e.target.value })}
            >
              <option value="Technical Conference">Technical Conference</option>
              <option value="Workshop">Workshop</option>
              <option value="Internal Training">Internal Training</option>
              <option value="Webinar">Webinar</option>
              <option value="Hackathon">Hackathon</option>
              <option value="Cultural">Cultural</option>
              <option value="General">General</option>
            </select>
          </div>

          <div className="form-row">
            <label htmlFor="ev-date">Date &amp; Time</label>
            <input
              id="ev-date"
              type="datetime-local"
              required
              value={form.date}
              onChange={(e) => setForm({ ...form, date: e.target.value })}
            />
          </div>

          <div className="form-row">
            <label htmlFor="ev-venue">Venue / Platform</label>
            <input
              id="ev-venue"
              type="text"
              required
              maxLength={200}
              value={form.venue}
              onChange={(e) => setForm({ ...form, venue: e.target.value })}
            />
          </div>

          <div className="form-row">
            <label htmlFor="ev-capacity">Seat Capacity</label>
            <input
              id="ev-capacity"
              type="number"
              min={1}
              max={100000}
              required
              value={form.capacity}
              onChange={(e) => setForm({ ...form, capacity: e.target.value })}
            />
          </div>

          <div className="form-row">
            <label htmlFor="ev-desc">Description</label>
            <textarea
              id="ev-desc"
              rows={3}
              maxLength={2000}
              value={form.description}
              onChange={(e) => setForm({ ...form, description: e.target.value })}
            />
          </div>

          <div className="actions-row">
            <button type="submit" className="btn-primary">
              {editingId ? 'Save Changes' : 'Create Draft Event'}
            </button>
            {editingId && (
              <button
                type="button"
                className="btn-secondary"
                onClick={() => {
                  setEditingId(null);
                  setForm(EMPTY_FORM);
                }}
              >
                Cancel Edit
              </button>
            )}
          </div>
        </form>
      </section>

      <section className="panel">
        <h2 className="page-title" style={{ fontSize: '1.25rem' }}>
          Managed Events
        </h2>

        {loading ? (
          <p>Loading managed events...</p>
        ) : events.length === 0 ? (
          <p>No events found.</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Title</th>
                  <th>Category</th>
                  <th>Date &amp; Time</th>
                  <th>Booked / Capacity</th>
                  <th>Waitlist</th>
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
                    <td>
                      {ev.seatsBooked} / {ev.capacity}
                    </td>
                    <td>{ev.waitlistCount}</td>
                    <td>
                      <StatusBadge status={ev.status} />
                    </td>
                    <td>
                      <div className="actions-row">
                        <Link className="btn btn-secondary" to={`/organiser/events/${ev.id}/participants`}>
                          Participants
                        </Link>
                        {ev.status !== 'Cancelled' && (
                          <button type="button" className="btn-secondary" onClick={() => startEdit(ev)}>
                            Edit
                          </button>
                        )}
                        {ev.status === 'Draft' && (
                          <button type="button" className="btn-primary" onClick={() => handlePublish(ev)}>
                            Publish
                          </button>
                        )}
                        {ev.status !== 'Cancelled' && (
                          <button type="button" className="btn-danger" onClick={() => handleCancel(ev)}>
                            Cancel Event
                          </button>
                        )}
                        <button type="button" className="btn-secondary" onClick={() => handleDelete(ev)}>
                          Delete
                        </button>
                      </div>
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
