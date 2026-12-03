import { useState } from 'react';
import { Link } from 'react-router-dom';
import api from '../services/api';

export default function ForgotPassword() {
  const [email, setEmail] = useState('');
  const [msg, setMsg] = useState('');
  const [err, setErr] = useState('');
  const [loading, setLoading] = useState(false);

  const submit = async (e) => {
    e.preventDefault(); setLoading(true); setErr(''); setMsg('');
    try {
      await api.post('/auth/forgot-password', { email });
      setMsg('If the email exists, a reset link has been sent.');
    } catch (e) {
      setErr(e.response?.data?.message || 'Request failed');
    } finally { setLoading(false); }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-[#F7F9F6]">
      <div className="bg-white p-8 rounded-lg shadow-lg w-full max-w-md">
        <h1 className="text-2xl font-bold text-[#173D2A] mb-2 text-center">Forgot Password</h1>
        {msg && <div className="bg-green-50 text-green-700 p-3 rounded mb-4 text-sm">{msg}</div>}
        {err && <div className="bg-red-50 text-red-600 p-3 rounded mb-4 text-sm">{err}</div>}
        <form onSubmit={submit} className="space-y-4">
          <input type="email" value={email} onChange={e=>setEmail(e.target.value)} required placeholder="Email" className="w-full border rounded px-3 py-2" />
          <button disabled={loading} className="w-full bg-[#173D2A] text-white py-2 rounded">{loading?'Sending...':'Send Reset Link'}</button>
        </form>
        <p className="text-sm text-center text-gray-500 mt-4"><Link to="/login" className="text-[#2E7D32] underline">Back to sign in</Link></p>
      </div>
    </div>
  );
}
