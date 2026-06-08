import { createRouter, createWebHistory } from 'vue-router';
import { useAuthStore } from '../stores/auth';

import HomeView from '../views/HomeView.vue';
import ComicDetailView from '../views/ComicDetailView.vue';
import ReaderView from '../views/ReaderView.vue';
import SearchView from '../views/SearchView.vue';
import CategoryComicsView from '../views/CategoryComicsView.vue';
import ListComicsView from '../views/ListComicsView.vue';
import LoginView from '../views/LoginView.vue';
import RegisterView from '../views/RegisterView.vue';
import FavoritesView from '../views/FavoritesView.vue';
import HistoryView from '../views/HistoryView.vue';
import NotificationsView from '../views/NotificationsView.vue';
import AdminDashboardView from '../views/AdminDashboardView.vue';
import ProfileView from '../views/ProfileView.vue';

const routes = [
  { path: '/', name: 'Home', component: HomeView },
  { path: '/detail/:slug', name: 'Detail', component: ComicDetailView },
  { path: '/reader', name: 'Reader', component: ReaderView },
  { path: '/search', name: 'Search', component: SearchView },
  { path: '/category/:slug', name: 'Category', component: CategoryComicsView },
  { path: '/list/:slug', name: 'List', component: ListComicsView },
  { path: '/login', name: 'Login', component: LoginView },
  { path: '/register', name: 'Register', component: RegisterView },
  { 
    path: '/profile', 
    name: 'Profile', 
    component: ProfileView,
    meta: { requiresAuth: true }
  },
  
  // Protected Routes
  { 
    path: '/favorites', 
    name: 'Favorites', 
    component: FavoritesView,
    meta: { requiresAuth: true }
  },
  { 
    path: '/history', 
    name: 'History', 
    component: HistoryView,
    meta: { requiresAuth: true }
  },
  { 
    path: '/notifications', 
    name: 'Notifications', 
    component: NotificationsView,
    meta: { requiresAuth: true }
  },
  { 
    path: '/admin', 
    name: 'Admin', 
    component: AdminDashboardView,
    meta: { requiresAuth: true, requiresAdmin: true }
  },
];

const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior(to, from, savedPosition) {
    if (savedPosition) {
      return savedPosition;
    } else {
      return { top: 0 };
    }
  }
});

router.beforeEach((to, from, next) => {
  const authStore = useAuthStore();
  
  if (to.meta.requiresAuth && !authStore.isAuthenticated) {
    next({ name: 'Login' });
  } else if (to.meta.requiresAdmin && !authStore.isModerator) {
    next({ name: 'Home' });
  } else {
    next();
  }
});

export default router;
