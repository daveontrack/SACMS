import { useState, useEffect } from 'react';
import { useSearchParams, useNavigate, Link } from 'react-router-dom';
import api from '../services/api';

export default function ResetPassword() {
  const [params] = useSearchParams();
  const navigate = useNavigate();
  const [email, setEmail] = useState(params.get('email') || '');
  const [token, setToken] = useState(params.get('token') || '');
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [msg, setMsg] = useState('');
  const [err, setErr] = useState('');
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    setEmail(params.get('email') || '');
    setToken(params.get('token') || '');
  }, [params]);

  const submit = async (e) => {
    e.preventDefault(); setLoading(true); setErr(''); setMsg('');
    if (password.length < 8) { setErr('Password must be at least 8 characters.'); setLoading(false); return; }
    if (password !== confirm) { setErr('Passwords do not match'); setLoading(false); return; }
    try {
      await api.post('/auth/reset-password', { email, token, newPassword: password });
      setMsg('Password reset successful. Redirecting to login...');
      setTimeout(() => navigate('/login'), 1500);
    } catch (e) {
      setErr(e.response?.data?.message || 'Reset failed (invalid/expired token)');
    } finally { setLoading(false); }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-[#F7F9F6]">
      <div className="bg-white p-8 rounded-lg shadow-lg w-full max-w-md">
        <h1 className="text-2xl font-bold text-[#173D2A] mb-2 text-center">Reset Password</h1>
        {msg && <div className="bg-green-50 text-green-700 p-3 rounded mb-4 text-sm">{msg}</div>}
        {err && <div className="bg-red-50 text-red-600 p-3 rounded mb-4 text-sm">{err}</div>}
        <form onSubmit={submit} className="space-y-4">
          <input type="email" value={email} onChange={e=>setEmail(e.target.value)} required placeholder="Email" className="w-full border rounded px-3 py-2" />
          <input type="password" value={password} onChange={e=>setPassword(e.target.value)} required placeholder="New password" className="w-full border rounded px-3 py-2" />
          <input type="password" value={confirm} onChange={e=>setConfirm(e.target.value)} required placeholder="Confirm new password" className="w-full border rounded px-3 py-2" />
          <button disabled={loading} className="w-full bg-[#173D2A] text-white py-2 rounded disabled:opacity-50">{loading?'Resetting...':'Reset Password'}</button>
        </form>
        <p className="text-sm text-center text-gray-500 mt-4"><Link to="/login" className="text-[#2E7D32] underline">Back to sign in</Link></p>
      </div>
    </div>
  );
}
