import { useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function BranchDetails() {
  const { id } = useParams();
  const qc = useQueryClient();
  const [userId, setUserId] = useState('');
  const [message, setMessage] = useState('');
  const branch = useQuery({ queryKey: ['branch', id], queryFn: async () => (await api.get(`/branches/${id}`)).data });
  const employees = useQuery({ queryKey: ['branch-employees', id], queryFn: async () => (await api.get(`/branches/${id}/employees`)).data });
  const users = useQuery({ queryKey: ['users-all'], queryFn: async () => (await api.get('/users', { params: { pageSize: 200 } })).data, retry: false });

  const assign = useMutation({
    mutationFn: (uid) => api.post(`/branches/${id}/employees`, { userId: uid }),
    onSuccess: () => { setMessage('Employee assigned.'); setUserId(''); qc.invalidateQueries({ queryKey: ['branch-employees', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Assignment failed.'),
  });
  const remove = useMutation({
    mutationFn: (uid) => api.delete(`/branches/${id}/employees/${uid}`),
    onSuccess: () => { setMessage('Employee removed.'); qc.invalidateQueries({ queryKey: ['branch-employees', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Remove failed.'),
  });

  if (branch.isLoading) return <div className="p-6">Loading branch...</div>;
  if (branch.isError || !branch.data) return <div className="p-6 text-red-600">Branch not found. <Link className="underline" to="/branches">Back</Link></div>;
  const b = branch.data;

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">{b.name}</h2>
        <Link to="/branches" className="text-sm underline">Back to branches</Link>
      </div>

      {message && <div className="rounded bg-green-50 border border-green-200 p-3 text-sm">{message}</div>}

      <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
        <Card><CardContent>
          <div className="text-xs text-gray-500">Branch info</div>
          <div className="text-sm mt-2 space-y-1">
            <div>Code: {b.code || '-'}</div>
            <div>Phone: {b.phone || '-'}</div>
            <div>Email: {b.email || '-'}</div>
            <div>Address: {[b.region, b.zone, b.woreda, b.streetAddress].filter(Boolean).join(', ') || '-'}</div>
            <div>Main branch: {b.isMainBranch ? 'Yes' : 'No'}</div>
            <div>Status: {b.isActive ? 'Active' : 'Inactive'}</div>
          </div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Assign employee</div>
          <div className="flex gap-2 mt-2">
            <select value={userId} onChange={e => setUserId(e.target.value)} className="border rounded px-3 py-2 flex-1">
              <option value="">Select employee</option>
              {(users.data?.items || []).map(u => <option key={u.id} value={u.id}>{u.fullName || u.email}</option>)}
            </select>
            <Button onClick={() => userId && assign.mutate(userId)} disabled={!userId || assign.isPending}>Assign</Button>
          </div>
          {users.isError && <div className="text-xs text-red-600 mt-2">User list requires Super Admin access.</div>}
          <div className="text-xs text-gray-500 mt-2">Tip: enter the employee's user id if the list is unavailable.</div>
          <input value={userId} onChange={e => setUserId(e.target.value)} placeholder="User ID (GUID)" className="border rounded px-3 py-2 w-full mt-2 text-xs" />
        </CardContent></Card>
      </div>

      <Card><CardContent className="p-0">
        <h3 className="p-3 font-semibold">Branch employees</h3>
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Name</th><th className="text-left p-3">Email</th><th className="text-left p-3">Phone</th><th className="p-3"></th></tr></thead>
          <tbody>
            {(employees.data || []).map(e => {
              const uid = e.userId || e.id;
              return (
                <tr key={uid} className="border-t">
                  <td className="p-3">{e.fullName || e.name || '-'}</td>
                  <td className="p-3">{e.email || '-'}</td>
                  <td className="p-3">{e.phone || '-'}</td>
                  <td className="p-3"><Button variant="danger" onClick={() => remove.mutate(uid)}>Remove</Button></td>
                </tr>
              );
            })}
          </tbody>
        </table>
        {employees.isLoading && <div className="p-4 text-gray-500">Loading employees...</div>}
        {!employees.isLoading && (employees.data || []).length === 0 && <div className="p-4 text-gray-500">No employees assigned to this branch.</div>}
      </CardContent></Card>
    </div>
  );
}