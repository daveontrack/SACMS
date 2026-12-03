import { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const ROLES = ['SuperAdmin', 'BusinessOwner', 'Manager', 'SalesManager', 'Salesperson', 'Accountant'];

export default function UserDetails() {
  const { id } = useParams();
  const qc = useQueryClient();
  const [form, setForm] = useState(null);
  const [message, setMessage] = useState('');
  const { data: user, isLoading, isError } = useQuery({ queryKey: ['user', id], queryFn: async () => (await api.get(`/users/${id}`)).data });

  useEffect(() => {
    if (user) setForm({ fullName: user.fullName, role: user.roles?.[0] ?? 'Salesperson', isActive: user.isActive });
  }, [user]);

  const save = useMutation({
    mutationFn: (d) => api.put(`/users/${id}`, d),
    onSuccess: () => { setMessage('User updated.'); qc.invalidateQueries({ queryKey: ['user', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Update failed.'),
  });
  const setRoles = useMutation({
    mutationFn: (role) => api.put(`/users/${id}/roles`, role),
    onSuccess: () => { setMessage('Role updated.'); qc.invalidateQueries({ queryKey: ['user', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Role change failed.'),
  });
  const setStatus = useMutation({
    mutationFn: (active) => api.patch(`/users/${id}/status`, active),
    onSuccess: () => { setMessage('Status updated.'); qc.invalidateQueries({ queryKey: ['user', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Status change failed.'),
  });

  if (isLoading) return <div className="p-6">Loading user...</div>;
  if (isError || !user) return <div className="p-6 text-red-600">User not found. <Link className="underline" to="/users">Back</Link></div>;

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">{user.fullName}</h2>
        <Link to="/users" className="text-sm underline">Back to users</Link>
      </div>

      {message && <div className="rounded bg-green-50 border border-green-200 p-3 text-sm">{message}</div>}

      <Card><CardContent>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-2 text-sm">
          <div>Email: {user.email}</div>
          <div>Status: {user.isActive ? 'Active' : 'Inactive'}</div>
          <div>Roles: {user.roles?.join(', ') || '-'}</div>
          <div>Created: {new Date(user.createdAt).toLocaleString('en-GB')}</div>
        </div>
      </CardContent></Card>

      {form && (
        <Card><CardContent>
          <h3 className="font-semibold mb-3">Edit user</h3>
          <form onSubmit={e => { e.preventDefault(); save.mutate(form); }} className="grid grid-cols-1 md:grid-cols-3 gap-3">
            <input required value={form.fullName} onChange={e => setForm({ ...form, fullName: e.target.value })} className="border rounded px-3 py-2" />
            <select value={form.role} onChange={e => setForm({ ...form, role: e.target.value })} className="border rounded px-3 py-2">
              {ROLES.map(r => <option key={r} value={r}>{r}</option>)}
            </select>
            <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={form.isActive} onChange={e => setForm({ ...form, isActive: e.target.checked })} /> Active</label>
            <Button type="submit" disabled={save.isPending}>Save</Button>
          </form>
        </CardContent></Card>
      )}

      <Card><CardContent className="space-y-3">
        <h3 className="font-semibold">Role management</h3>
        <div className="flex flex-wrap gap-2">
          {ROLES.map(r => (
            <Button key={r} variant={user.roles?.includes(r) ? 'primary' : 'secondary'} onClick={() => setRoles.mutate(r)}>{r}</Button>
          ))}
        </div>
        <div className="flex gap-2">
          <Button variant={user.isActive ? 'danger' : 'primary'} onClick={() => setStatus.mutate(!user.isActive)}>
            {user.isActive ? 'Deactivate account' : 'Activate account'}
          </Button>
        </div>
      </CardContent></Card>
    </div>
  );
}