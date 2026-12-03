import { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import { Card, CardContent } from '../components/ui/Card';
import Button from '../components/ui/Button';

const money = (v) => `${Number(v ?? 0).toLocaleString('en-ET', { minimumFractionDigits: 2 })} ETB`;

export default function ProductDetails() {
  const { id } = useParams();
  const qc = useQueryClient();
  const [form, setForm] = useState(null);
  const [message, setMessage] = useState('');
  const { data: product, isLoading, isError } = useQuery({ queryKey: ['product', id], queryFn: async () => (await api.get(`/products/${id}`)).data });

  useEffect(() => {
    if (product) setForm({
      name: product.name ?? '', sku: product.sku ?? '', barcode: product.barcode ?? '', description: product.description ?? '',
      purchasePrice: product.purchasePrice ?? 0, sellingPrice: product.sellingPrice ?? 0, unit: product.unit ?? 'Piece',
      minStock: product.minStock ?? 0, isTaxable: product.isTaxable, taxRate: product.taxRate ?? 0,
    });
  }, [product]);

  const save = useMutation({
    mutationFn: (d) => api.put(`/products/${id}`, { ...d, purchasePrice: Number(d.purchasePrice), sellingPrice: Number(d.sellingPrice), minStock: Number(d.minStock), taxRate: Number(d.taxRate) }),
    onSuccess: () => { setMessage('Product saved.'); qc.invalidateQueries({ queryKey: ['product', id] }); qc.invalidateQueries({ queryKey: ['products'] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Save failed.'),
  });
  const upload = useMutation({
    mutationFn: (file) => { const fd = new FormData(); fd.append('file', file); return api.post(`/products/${id}/image`, fd, { headers: { 'Content-Type': 'multipart/form-data' } }); },
    onSuccess: () => { setMessage('Image uploaded.'); qc.invalidateQueries({ queryKey: ['product', id] }); },
    onError: (e) => setMessage(e.response?.data?.message || 'Upload failed.'),
  });

  if (isLoading) return <div className="p-6">Loading product...</div>;
  if (isError || !product) return <div className="p-6 text-red-600">Product not found. <Link className="underline" to="/products">Back</Link></div>;

  const set = (k, v) => setForm(f => ({ ...f, [k]: v }));
  const lowStock = Number(product.stockQuantity) <= Number(product.minStock);

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-bold text-[#173D2A]">{product.name}</h2>
        <Link to="/products" className="text-sm underline">Back to products</Link>
      </div>

      {message && <div className="rounded bg-green-50 border border-green-200 p-3 text-sm">{message}</div>}

      <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
        <Card><CardContent>
          <div className="text-xs text-gray-500">Stock</div>
          <div className={`text-2xl font-bold ${lowStock ? 'text-red-600' : 'text-[#173D2A]'}`}>{product.stockQuantity} {product.unit}</div>
          <div className="text-xs text-gray-500 mt-1">Minimum: {product.minStock}</div>
          {lowStock && <div className="text-xs text-red-600 mt-1">Low stock</div>}
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Pricing</div>
          <div className="text-sm">Purchase: {money(product.purchasePrice)}</div>
          <div className="text-sm font-semibold">Selling: {money(product.sellingPrice)}</div>
          <div className="text-xs text-gray-500 mt-1">Tax: {product.isTaxable ? `${product.taxRate}%` : 'Exempt'}</div>
        </CardContent></Card>
        <Card><CardContent>
          <div className="text-xs text-gray-500">Classification</div>
          <div className="text-sm">SKU: {product.sku || '-'}</div>
          <div className="text-sm">Category: {product.categoryName || '-'}</div>
          <div className="text-sm">Brand: {product.brandName || '-'}</div>
          <div className="text-sm">Status: {product.status}</div>
        </CardContent></Card>
      </div>

      <Card><CardContent>
        <h3 className="font-semibold mb-3">Product image</h3>
        {product.imageUrl && <img src={product.imageUrl} alt={product.name} className="h-32 w-32 object-cover rounded border mb-3" />}
        <input type="file" accept="image/*" onChange={e => e.target.files?.[0] && upload.mutate(e.target.files[0])} className="text-sm" />
        {upload.isPending && <div className="text-xs text-gray-500 mt-1">Uploading...</div>}
      </CardContent></Card>

      {form && (
        <Card><CardContent>
          <h3 className="font-semibold mb-3">Edit product</h3>
          <form onSubmit={e => { e.preventDefault(); save.mutate(form); }} className="grid grid-cols-1 md:grid-cols-3 gap-3">
            <input required value={form.name} onChange={e => set('name', e.target.value)} placeholder="Name" className="border rounded px-3 py-2" />
            <input value={form.sku} onChange={e => set('sku', e.target.value)} placeholder="SKU" className="border rounded px-3 py-2" />
            <input value={form.barcode} onChange={e => set('barcode', e.target.value)} placeholder="Barcode" className="border rounded px-3 py-2" />
            <input type="number" step="0.01" value={form.purchasePrice} onChange={e => set('purchasePrice', e.target.value)} placeholder="Purchase price" className="border rounded px-3 py-2" />
            <input type="number" step="0.01" value={form.sellingPrice} onChange={e => set('sellingPrice', e.target.value)} placeholder="Selling price" className="border rounded px-3 py-2" />
            <input value={form.unit} onChange={e => set('unit', e.target.value)} placeholder="Unit" className="border rounded px-3 py-2" />
            <input type="number" step="0.01" value={form.minStock} onChange={e => set('minStock', e.target.value)} placeholder="Minimum stock" className="border rounded px-3 py-2" />
            <input type="number" step="0.01" value={form.taxRate} onChange={e => set('taxRate', e.target.value)} placeholder="Tax rate %" className="border rounded px-3 py-2" />
            <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={form.isTaxable} onChange={e => set('isTaxable', e.target.checked)} /> Taxable</label>
            <input value={form.description} onChange={e => set('description', e.target.value)} placeholder="Description" className="border rounded px-3 py-2 md:col-span-2" />
            <Button type="submit" disabled={save.isPending}>Save changes</Button>
          </form>
        </CardContent></Card>
      )}
    </div>
  );
}