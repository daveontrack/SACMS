import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

export default function Products() {
  const qc = useQueryClient();
  const [search, setSearch] = useState('');
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState(null);
  const [form, setForm] = useState({ name: '', sku: '', barcode: '', categoryId: '', brandId: '', purchasePrice: 0, sellingPrice: 0, unit: 0, initialStock: 0, minStock: 0, imageUrl: '' });

  const { data: products } = useQuery({ queryKey: ['products', search], queryFn: async () => (await api.get('/products', { params: { search, pageSize: 100 } })).data });
  const { data: categories } = useQuery({ queryKey: ['categories'], queryFn: async () => (await api.get('/categories')).data });
  const { data: brands } = useQuery({ queryKey: ['brands'], queryFn: async () => (await api.get('/brands')).data });

  const create = useMutation({
    mutationFn: (d) => api.post('/products', d),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['products'] }); setShowForm(false); resetForm(); },
  });
  const update = useMutation({
    mutationFn: ({ id, d }) => api.put(`/products/${id}`, d),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['products'] }); setEditing(null); resetForm(); },
  });
  const uploadImage = useMutation({
    mutationFn: ({ id, file }) => {
      const fd = new FormData(); fd.append('file', file);
      return api.post(`/products/${id}/image`, fd, { headers: { 'Content-Type': 'multipart/form-data' } });
    },
    onSuccess: () => qc.invalidateQueries({ queryKey: ['products'] }),
  });

  const del = useMutation({
    mutationFn: (id) => api.delete(`/products/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['products'] }),
  });

  const resetForm = () => setForm({ name: '', sku: '', barcode: '', categoryId: '', brandId: '', purchasePrice: 0, sellingPrice: 0, unit: 0, initialStock: 0, minStock: 0, imageUrl: '' });
  const startEdit = (p) => {
    setEditing(p.id);
    setForm({ name: p.name, sku: p.sku || '', barcode: p.barcode || '', categoryId: p.categoryId || '', brandId: p.brandId || '', purchasePrice: p.purchasePrice, sellingPrice: p.sellingPrice, unit: 0, initialStock: 0, minStock: p.minStock, imageUrl: p.imageUrl || '' });
    setShowForm(true);
  };
  const submit = (e) => {
    e.preventDefault();
    const payload = { name: form.name, sku: form.sku, barcode: form.barcode, categoryId: form.categoryId || null, brandId: form.brandId || null, unit: Number(form.unit), purchasePrice: Number(form.purchasePrice), sellingPrice: Number(form.sellingPrice), minStock: Number(form.minStock), imageUrl: form.imageUrl || null };
    if (editing) update.mutate({ id: editing, d: payload }); else create.mutate({ ...payload, initialStock: Number(form.initialStock) });
  };

  const items = products?.items || [];

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">Products</h2>
        <Button onClick={() => setShowForm(!showForm)}>{showForm ? 'Cancel' : 'New Product'}</Button>
      </div>
      <input value={search} onChange={e => setSearch(e.target.value)} placeholder="Search products..." className="w-full md:w-80 border rounded px-3 py-2" />

      {showForm && (
        <Card><CardContent>
          <form onSubmit={submit} className="grid grid-cols-1 md:grid-cols-4 gap-3">
            <input required placeholder="Name" value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} className="border rounded px-3 py-2" />
            <input placeholder="SKU" value={form.sku} onChange={e => setForm({ ...form, sku: e.target.value })} className="border rounded px-3 py-2" />
            <input placeholder="Barcode" value={form.barcode} onChange={e => setForm({ ...form, barcode: e.target.value })} className="border rounded px-3 py-2" />
            <select value={form.categoryId} onChange={e => setForm({ ...form, categoryId: e.target.value })} className="border rounded px-3 py-2">
              <option value="">Category</option>
              {(categories || []).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
            <select value={form.brandId} onChange={e => setForm({ ...form, brandId: e.target.value })} className="border rounded px-3 py-2">
              <option value="">Brand</option>
              {(brands || []).map(b => <option key={b.id} value={b.id}>{b.name}</option>)}
            </select>
            <input type="number" step="0.01" placeholder="Purchase Price" value={form.purchasePrice} onChange={e => setForm({ ...form, purchasePrice: e.target.value })} className="border rounded px-3 py-2" />
            <input type="number" step="0.01" placeholder="Selling Price" value={form.sellingPrice} onChange={e => setForm({ ...form, sellingPrice: e.target.value })} className="border rounded px-3 py-2" />
            <select value={form.unit} onChange={e => setForm({ ...form, unit: e.target.value })} className="border rounded px-3 py-2">
              <option value={0}>Piece</option><option value={1}>Kg</option><option value={2}>Gram</option><option value={3}>Liter</option><option value={5}>Box</option>
            </select>
            <input type="number" placeholder="Initial Stock" value={form.initialStock} onChange={e => setForm({ ...form, initialStock: e.target.value })} className="border rounded px-3 py-2" />
            <input type="number" placeholder="Min Stock" value={form.minStock} onChange={e => setForm({ ...form, minStock: e.target.value })} className="border rounded px-3 py-2" />
            <input type="file" accept="image/*" onChange={e => { if (e.target.files?.[0] && editing) uploadImage.mutate({ id: editing, file: e.target.files[0] }); }} className="border rounded px-3 py-2" />
            <Button type="submit">{editing ? 'Update' : 'Save'}</Button>
            {editing && <Button variant="secondary" onClick={() => { setEditing(null); resetForm(); setShowForm(false); }}>Cancel</Button>}
          </form>
        </CardContent></Card>
      )}

      <Card><CardContent className="p-0">
        <table className="w-full text-sm">
          <thead className="bg-gray-50">
            <tr>
              <th className="text-left p-3">Image</th>
              <th className="text-left p-3">Name</th>
              <th className="text-left p-3">SKU</th>
              <th className="text-left p-3">Category</th>
              <th className="text-left p-3">Price</th>
              <th className="text-left p-3">Stock</th>
              <th className="p-3"></th>
            </tr>
          </thead>
          <tbody>
            {items.map(p => (
              <tr key={p.id} className="border-t">
                <td className="p-3">{p.imageUrl ? <img src={p.imageUrl} alt={p.name} className="w-10 h-10 object-cover rounded" /> : '-'}</td>
                <td className="p-3"><Link to={`/products/${p.id}`} className="text-[#2E7D32] underline">{p.name}</Link></td>
                <td className="p-3">{p.sku}</td>
                <td className="p-3">{p.categoryName}</td>
                <td className="p-3">{p.sellingPrice}</td>
                <td className="p-3">{p.stockQuantity}</td>
                <td className="p-3 flex gap-1">
                  <Button variant="secondary" onClick={() => startEdit(p)}>Edit</Button>
                  <Button variant="danger" onClick={() => del.mutate(p.id)}>Delete</Button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {items.length === 0 && <div className="p-6 text-center text-gray-500">No products found</div>}
      </CardContent></Card>
    </div>
  );
}
