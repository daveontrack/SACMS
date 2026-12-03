import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { homeForRoles } from '../lib/roles';

export default function Login() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const next = params.get('next');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setLoading(true); setError('');
    try {
      const data = await login(email, password);
      if (data?.user?.mustChangePassword) navigate('/change-password');
      else if (next && next.startsWith('/') && !next.startsWith('//')) navigate(next, { replace: true });
      else navigate(homeForRoles(data?.user?.roles), { replace: true });
    } catch (err) {
      setError(err.response?.data?.message || 'Login failed');
    } finally { setLoading(false); }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-[#F7F9F6]">
      <div className="bg-white p-8 rounded-lg shadow-lg w-full max-w-md">
        <h1 className="text-2xl font-bold text-[#173D2A] mb-2 text-center">Ethiopia SCMS</h1>
        <p className="text-gray-500 text-center mb-6">Sales & Customer Management</p>
        {error && <div className="bg-red-50 text-red-600 p-3 rounded mb-4 text-sm">{error}</div>}
        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-sm font-medium mb-1">Email</label>
            <input type="email" value={email} onChange={e => setEmail(e.target.value)} required
              className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]" />
          </div>
          <div>
            <label className="block text-sm font-medium mb-1">Password</label>
            <input type="password" value={password} onChange={e => setPassword(e.target.value)} required
              className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]" />
          </div>
          <button type="submit" disabled={loading}
            className="w-full bg-[#173D2A] text-white py-2 rounded hover:bg-[#2E7D32] disabled:opacity-50">
            {loading ? 'Signing in...' : 'Sign In'}
          </button>
        </form>
        <p className="text-sm text-center text-gray-500 mt-4">
          New business? <Link to="/register" className="text-[#2E7D32] underline">Create an account</Link>
        </p>
      </div>
    </div>
  );
}
