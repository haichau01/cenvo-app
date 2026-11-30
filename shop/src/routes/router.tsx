import { createBrowserRouter } from 'react-router'
import { ComingSoonPage } from '@/features/home/pages/ComingSoonPage'
import { HomePage } from '@/features/home/pages/HomePage'
import { ShopLayout } from './ShopLayout'

export const router = createBrowserRouter([
  {
    Component: ShopLayout,
    children: [
      { index: true, Component: HomePage },
      { path: '/ca-phe', element: <ComingSoonPage title="Cà phê" /> },
      { path: '/rua-xe', element: <ComingSoonPage title="Rửa xe" /> },
      { path: '/gia-dung', element: <ComingSoonPage title="Gia dụng" /> },
      { path: '/don', element: <ComingSoonPage title="Đơn của tôi" /> },
      { path: '*', element: <ComingSoonPage title="Không tìm thấy trang" /> },
    ],
  },
])
