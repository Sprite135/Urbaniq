import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import ProductDetailPage from './ProductDetailPage';

const mocks = vi.hoisted(() => ({
  dispatch: vi.fn(),
  product: { id: 'product', slug: 'test', productName: 'Producto de prueba', price: 589.99, discount: 0, quantity: 5, description: 'Prueba', specifications: { Memoria: '16 GB' }, categoryId: 1, images: [], imagesByColor: {}, variants: [{ id: 'variant', color: 'Default', size: 'Standard', quantity: 5 }], availableColors: ['Default'], availableSizes: ['Standard'] },
}));
vi.mock('react-redux', () => ({ useSelector: () => null, useDispatch: () => mocks.dispatch }));
vi.mock('./catalogApiSlice', () => ({ useGetProductBySlugQuery: () => ({ data: mocks.product }), useGetProductsByCategoryQuery: () => ({}), useGetReviewsQuery: () => ({}), useCreateReviewMutation: () => [vi.fn()] }));
vi.mock('@/features/cart/cartApiSlice', () => ({ useAddToCartMutation: () => [vi.fn(), { isLoading: false }] }));
vi.mock('@/features/wishlist/WishlistHeartButton', () => ({ default: () => null }));
vi.mock('./components/ProductCard', () => ({ default: () => null }));
afterEach(() => { cleanup(); vi.clearAllMocks(); });

describe('product specifications', () => {
  it('shows the technical specifications returned by the catalog', () => {
    vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
    render(<MemoryRouter initialEntries={['/product/test']}><Routes><Route path="/product/:slug" element={<ProductDetailPage />} /></Routes></MemoryRouter>);
    expect(screen.getByRole('region', { name: 'Especificaciones técnicas' })).toHaveTextContent('Memoria');
    expect(screen.getByText('16 GB')).toBeInTheDocument();
  });
});
