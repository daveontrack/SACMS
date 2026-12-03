import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Notifications() {
  const qc = useQueryClient();
  const [page, setPage] = useState(1);
  const { data } = useQuery({ queryKey: ['notifications', page], queryFn: async () => (await api.get('/notifications', { params: { page, pageSize: 20 } })).data });
  const markRead = useMutation({ mutationFn: (id) => api.patch(`/notifications/${id}/read`), onSuccess: () => qc.invalidateQueries({ queryKey: ['notifications'] }) });
  const markAll = useMutation({ mutationFn: () => api.patch('/notifications/read-all'), onSuccess: () => qc.invalidateQueries({ queryKey: ['notifications'] }) });

  return (
    <div className="space-y-4">
      <h2 className="text-2xl font-bold text-[#173D2A]">Notifications</h2>
      <Button onClick={() => markAll.mutate()}>Mark all read</Button>
      <div className="space-y-2">
        {(data || []).map(n => (
          <Card key={n.id}><CardContent className="flex justify-between items-center">
            <div>
              <div className="font-semibold">{n.title}</div>
              <div className="text-sm text-gray-600">{n.message}</div>
              <div className="text-xs text-gray-400">{n.createdAt}</div>
            </div>
            {!n.isRead && <Button variant="secondary" onClick={() => markRead.mutate(n.id)}>Mark read</Button>}
          </CardContent></Card>
        ))}
      </div>
      <div className="flex gap-2">
        <Button variant="secondary" onClick={() => setPage(p => Math.max(1, p - 1))}>Prev</Button>
        <Button variant="secondary" onClick={() => setPage(p => p + 1)}>Next</Button>
      </div>
    </div>
  );
}