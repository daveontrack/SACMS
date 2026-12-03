import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const date = (v) => v ? new Date(v).toLocaleString('en-GB') : '-';

export default function InventoryTransactions() {
  const [page, setPage] = useState(1);
  const { data, isLoading, isError } = useQuery({ queryKey: ['inventory-transactions', page], queryFn: async () => (await api.get('/inventory/transactions', { params: { page, pageSize: 20 } })).data });
  const items = data?.items || [];

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">Inventory Transactions</h2>
        <Link to="/inventory" className="text-sm underline">Back to inventory</Link>
      </div>
      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50"><tr>
            <th className="text-left p-3">Date</th><th className="text-left p-3">Product</th><th className="text-left p-3">Type</th><th className="text-left p-3">Quantity</th><th className="text-left p-3">Balance after</th><th className="text-left p-3">Reference</th>
          </tr></thead>
          <tbody>
            {items.map(t => (
              <tr key={t.id} className="border-t">
                <td className="p-3">{date(t.transactionDate)}</td>
                <td className="p-3">{t.productName || t.productId}</td>
                <td className="p-3">{t.type}</td>
                <td className="p-3">{t.quantity}</td>
                <td className="p-3">{t.balanceAfter}</td>
                <td className="p-3">{t.reference || '-'}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {isLoading && <div className="p-6 text-center text-gray-500">Loading transactions...</div>}
        {isError && <div className="p-6 text-center text-red-600">Could not load inventory transactions.</div>}
        {!isLoading && !isError && items.length === 0 && <div className="p-6 text-center text-gray-500">No inventory transactions yet.</div>}
      </CardContent></Card>

      {data && data.totalCount > data.pageSize && (
        <div className="flex gap-2 items-center">
          <Button variant="secondary" onClick={() => setPage(p => Math.max(1, p - 1))} disabled={page === 1}>Prev</Button>
          <span className="text-sm">Page {data.page} of {Math.ceil(data.totalCount / data.pageSize)}</span>
          <Button variant="secondary" onClick={() => setPage(p => p + 1)} disabled={page >= Math.ceil(data.totalCount / data.pageSize)}>Next</Button>
        </div>
      )}
    </div>
  );
}