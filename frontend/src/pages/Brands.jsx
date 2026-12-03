import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Brands() {
  const qc = useQueryClient();
  const [name, setName] = useState('');
  const [desc, setDesc] = useState('');
  const { data: brands } = useQuery({ queryKey: ['brands'], queryFn: async () => (await api.get('/brands')).data });
  const create = useMutation({ mutationFn: (d) => api.post('/brands', d), onSuccess: () => { qc.invalidateQueries({ queryKey: ['brands'] }); setName(''); setDesc(''); } });
  const setStatus = useMutation({ mutationFn: ({ id, isActive }) => api.patch(`/brands/${id}/status`, null, { params: { isActive } }), onSuccess: () => qc.invalidateQueries({ queryKey: ['brands'] }) });
  const list = Array.isArray(brands) ? brands : (brands?.items || []);
  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Brands</h2>
      <Card><CardContent className="flex gap-2">
        <input value={name} onChange={e => setName(e.target.value)} placeholder="Name" className="border rounded px-3 py-2" />
        <input value={desc} onChange={e => setDesc(e.target.value)} placeholder="Description" className="border rounded px-3 py-2" />
        <Button onClick={() => create.mutate({ name, description: desc })} disabled={!name}>Add</Button>
      </CardContent></Card>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr><th className="text-left p-3">Name</th><th className="text-left p-3">Description</th><th className="text-left p-3">Status</th><th className="p-3"></th></tr></thead>
          <tbody>{list.map(b => (
            <tr key={b.id} className="border-t">
              <td className="p-3">{b.name}</td><td className="p-3">{b.description}</td>
              <td className="p-3">{b.isActive ? 'Active' : 'Inactive'}</td>
              <td className="p-3"><Button variant="secondary" onClick={() => setStatus.mutate({ id: b.id, isActive: !b.isActive })}>{b.isActive ? 'Deactivate' : 'Activate'}</Button></td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent></Card>
    </div>
  );
}
EOF