import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import api from '../services/api';

export default function ChangePassword() {
  const { user, setUser } = useAuth();
  const [current, setCurrent] = useState('');
  const [next, setNext] = useState('');
  const [confirm, setConfirm] = useState('');
  const [msg, setMsg] = useState('');
  const [err, setErr] = useState('');
  const navigate = useNavigate();

  const submit = async (e) => {
    e.preventDefault();
    setErr(''); setMsg('');
    if (next !== confirm) { setErr('Passwords do not match'); return; }
    try {
      await api.post('/auth/change-password', { currentPassword: current, newPassword: next });
      const updated = { ...user, mustChangePassword: false };
      localStorage.setItem('user', JSON.stringify(updated));
      setUser(updated);
      setMsg('Password changed successfully');
      setTimeout(() => navigate('/'), 1000);
    } catch (e) {
      setErr(e.response?.data?.message || 'Failed to change password');
    }
  };

  return (
    <div className="max-w-md mx-auto mt-12 bg-white rounded-xl shadow p-6">
      <h2 className="text-xl font-semibold mb-4">Change Password</h2>
      {user?.mustChangePassword && <p className="text-amber-600 mb-3">You must change your default password before continuing.</p>}
      <form onSubmit={submit} className="space-y-3">
        <input type="password" placeholder="Current password" value={current} onChange={e=>setCurrent(e.target.value)} className="w-full border rounded px-3 py-2" required />
        <input type="password" placeholder="New password" value={next} onChange={e=>setNext(e.target.value)} className="w-full border rounded px-3 py-2" required />
        <input type="password" placeholder="Confirm new password" value={confirm} onChange={e=>setConfirm(e.target.value)} className="w-full border rounded px-3 py-2" required />
        {err && <p className="text-red-600 text-sm">{err}</p>}
        {msg && <p className="text-green-600 text-sm">{msg}</p>}
        <button className="w-full bg-[#173D2A] text-white py-2 rounded">Change Password</button>
      </form>
    </div>
  );
}
