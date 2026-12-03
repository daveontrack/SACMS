import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

const REGIONS = ['Addis Ababa', 'Afar', 'Amhara', 'Benishangul-Gumuz', 'Dire Dawa', 'Gambella', 'Harari', 'Oromia', 'Sidama', 'Somali', 'South West Ethiopia', 'Tigray'];

export default function Register() {
  const { registerBusiness } = useAuth();
  const navigate = useNavigate();
  const [form, setForm] = useState({
    fullName: '', businessName: '', email: '', phone: '', region: '', address: '', password: '', confirm: '',
  });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const set = (k, v) => setForm(f => ({ ...f, [k]: v }));

  const validate = () => {
    if (!form.fullName.trim()) return 'Full name is required.';
    if (!form.businessName.trim()) return 'Business name is required.';
    if (!/^\S+@\S+\.\S+$/.test(form.email)) return 'Enter a valid email address.';
    if (form.phone && !/^(\+251\d{9}|0[79]\d{8})$/.test(form.phone.replace(/\s/g, ''))) return 'Enter a valid Ethiopian phone number (e.g. 0912345678).';
    if (form.password.length < 8) return 'Password must be at least 8 characters.';
    if (!/[A-Z]/.test(form.password) || !/[a-z]/.test(form.password) || !/\d/.test(form.password) || !/[^A-Za-z0-9]/.test(form.password))
      return 'Password must include upper case, lower case, a number and a symbol.';
    if (form.password !== form.confirm) return 'Passwords do not match.';
    return '';
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    const v = validate();
    if (v) { setError(v); return; }
    setLoading(true); setError('');
    try {
      await registerBusiness({
        fullName: form.fullName.trim(),
        businessName: form.businessName.trim(),
        email: form.email.trim(),
        phone: form.phone.replace(/\s/g, '') || null,
        region: form.region || null,
        address: form.address || null,
        password: form.password,
      });
      navigate('/');
    } catch (err) {
      setError(err.response?.data?.message || 'Registration failed. Please try again.');
    } finally { setLoading(false); }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-[#F7F9F6] py-8 px-4">
      <div className="bg-white p-8 rounded-lg shadow-lg w-full max-w-lg">
        <h1 className="text-2xl font-bold text-[#173D2A] mb-1 text-center">Create your business account</h1>
        <p className="text-gray-500 text-center mb-6 text-sm">Start managing sales, inventory and customers with Ethiopia SCMS.</p>
        {error && <div className="bg-red-50 text-red-600 p-3 rounded mb-4 text-sm">{error}</div>}
        <form onSubmit={handleSubmit} className="space-y-3">
          <div>
            <label className="block text-sm font-medium mb-1">Owner full name</label>
            <input value={form.fullName} onChange={e => set('fullName', e.target.value)} required className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]" />
          </div>
          <div>
            <label className="block text-sm font-medium mb-1">Business name</label>
            <input value={form.businessName} onChange={e => set('businessName', e.target.value)} required className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]" />
          </div>
          <div>
            <label className="block text-sm font-medium mb-1">Email</label>
            <input type="email" value={form.email} onChange={e => set('email', e.target.value)} required className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]" />
          </div>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-medium mb-1">Phone</label>
              <input value={form.phone} onChange={e => set('phone', e.target.value)} placeholder="0912345678" className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]" />
            </div>
            <div>
              <label className="block text-sm font-medium mb-1">Region</label>
              <select value={form.region} onChange={e => set('region', e.target.value)} className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]">
                <option value="">Select region</option>
                {REGIONS.map(r => <option key={r} value={r}>{r}</option>)}
              </select>
            </div>
          </div>
          <div>
            <label className="block text-sm font-medium mb-1">Address</label>
            <input value={form.address} onChange={e => set('address', e.target.value)} className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]" />
          </div>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-medium mb-1">Password</label>
              <input type="password" value={form.password} onChange={e => set('password', e.target.value)} required className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]" />
            </div>
            <div>
              <label className="block text-sm font-medium mb-1">Confirm password</label>
              <input type="password" value={form.confirm} onChange={e => set('confirm', e.target.value)} required className="w-full border rounded px-3 py-2 focus:outline-none focus:ring-2 focus:ring-[#2E7D32]" />
            </div>
          </div>
          <button type="submit" disabled={loading} className="w-full bg-[#173D2A] text-white py-2 rounded hover:bg-[#2E7D32] disabled:opacity-50">
            {loading ? 'Creating account...' : 'Create account'}
          </button>
        </form>
        <p className="text-sm text-center text-gray-500 mt-4">
          Already have an account? <Link to="/login" className="text-[#2E7D32] underline">Sign in</Link>
        </p>
      </div>
    </div>
  );
}