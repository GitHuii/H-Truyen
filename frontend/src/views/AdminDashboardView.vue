<template>
  <div class="container page-fade admin-dashboard">
    <h2 class="section-title">
      <span class="title-left-flex">
        <span class="material-icons-round section-title-icon">settings</span>
        Bảng Quản Trị Hệ Thống
      </span>
    </h2>

    <!-- Admin Tabs Header -->
    <div class="tabs-header glass">
      <button 
        class="tab-btn btn-flex" 
        :class="{ active: activeTab === 'overview' }" 
        @click="activeTab = 'overview'"
      >
        <span class="material-icons-round">bar_chart</span>
        Tổng quan & Báo cáo
      </button>
      <button 
        class="tab-btn btn-flex" 
        :class="{ active: activeTab === 'users' }" 
        @click="activeTab = 'users'"
      >
        <span class="material-icons-round">people</span>
        Quản lý độc giả
      </button>
      <button 
        class="tab-btn btn-flex" 
        :class="{ active: activeTab === 'system' }" 
        @click="activeTab = 'system'"
      >
        <span class="material-icons-round">bolt</span>
        Hệ thống & Đồng bộ
      </button>
    </div>

    <!-- TAB 1: OVERVIEW & REPORTS -->
    <div v-if="activeTab === 'overview'" class="tab-content">
      <!-- Stats Grid -->
      <div class="stats-grid">
        <div class="stat-card glass">
          <div class="stat-icon users-icon">
            <span class="material-icons-round font-icon-large">people</span>
          </div>
          <div class="stat-info">
            <h3>Tổng độc giả</h3>
            <p class="stat-value">{{ stats.totalUsers || 0 }}</p>
          </div>
        </div>
        <div class="stat-card glass">
          <div class="stat-icon reads-icon">
            <span class="material-icons-round font-icon-large">menu_book</span>
          </div>
          <div class="stat-info">
            <h3>Tổng lượt đọc</h3>
            <p class="stat-value">{{ stats.totalReads || 0 }}</p>
          </div>
        </div>
        <div class="stat-card glass">
          <div class="stat-icon comments-icon">
            <span class="material-icons-round font-icon-large">chat</span>
          </div>
          <div class="stat-info">
            <h3>Tổng bình luận</h3>
            <p class="stat-value">{{ stats.totalComments || 0 }}</p>
          </div>
        </div>
        <div class="stat-card glass">
          <div class="stat-icon reports-icon">
            <span class="material-icons-round font-icon-large">warning</span>
          </div>
          <div class="stat-info">
            <h3>Báo cáo chờ duyệt</h3>
            <p class="stat-value">{{ reports.length || 0 }}</p>
          </div>
        </div>
      </div>

      <!-- Top Comic Lists -->
      <div class="ranking-section">
        <div class="ranking-card glass">
          <h3 class="ranking-title flex-title">
            <span class="material-icons-round font-icon-medium color-primary">favorite</span>
            Top Truyện Theo Dõi Nhiều Nhất
          </h3>
          <ul v-if="stats.topFollowed && stats.topFollowed.length">
            <li v-for="(item, idx) in stats.topFollowed" :key="item.slug" class="rank-item">
              <span class="rank-number" :class="'rank-' + (idx + 1)">{{ idx + 1 }}</span>
              <router-link :to="'/detail/' + item.slug" class="rank-name">{{ item.name }}</router-link>
              <span class="rank-count btn-flex">
                {{ item.count }} 
                <span class="material-icons-round text-danger" style="font-size: 14px;">favorite</span>
              </span>
            </li>
          </ul>
          <p v-else class="empty-text">Chưa có dữ liệu thống kê.</p>
        </div>

        <div class="ranking-card glass">
          <h3 class="ranking-title flex-title">
            <span class="material-icons-round font-icon-medium color-secondary">bar_chart</span>
            Top Truyện Đọc Nhiều Nhất
          </h3>
          <ul v-if="stats.topRead && stats.topRead.length">
            <li v-for="(item, idx) in stats.topRead" :key="item.slug" class="rank-item">
              <span class="rank-number" :class="'rank-' + (idx + 1)">{{ idx + 1 }}</span>
              <router-link :to="'/detail/' + item.slug" class="rank-name">{{ item.name }}</router-link>
              <span class="rank-count">{{ item.count }} lượt</span>
            </li>
          </ul>
          <p v-else class="empty-text">Chưa có dữ liệu thống kê.</p>
        </div>
      </div>

      <!-- Pending Reports Section -->
      <section class="reports-section section-container">
        <h3 class="section-subtitle flex-title">
          <span class="material-icons-round font-icon-medium color-danger">gavel</span>
          Báo cáo bình luận vi phạm
        </h3>

        <div v-if="loadingReports" class="loading-state">
          <div class="spinner"></div> Đang tải danh sách báo cáo...
        </div>

        <div v-else-if="reports.length === 0" class="empty-state glass">
          <div class="empty-icon">
            <span class="material-icons-round" style="font-size: 48px; color: var(--color-success);">celebration</span>
          </div>
          <p>Tuyệt vời! Không có báo cáo bình luận nào đang chờ duyệt.</p>
        </div>

        <div v-else class="reports-table-container glass">
          <!-- Desktop Table -->
          <table class="reports-table">
            <thead>
              <tr>
                <th>Người báo cáo</th>
                <th>Bình luận vi phạm</th>
                <th>Lý do</th>
                <th>Thời gian</th>
                <th class="actions-header">Thao tác</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="report in reports" :key="report.id">
                <td class="reported-by">
                  <strong>{{ report.reportedBy }}</strong>
                </td>
                <td class="comment-content">
                  <span class="quote">“{{ report.commentContent }}”</span>
                </td>
                <td>
                  <span class="reason-tag">{{ report.reason }}</span>
                </td>
                <td class="report-date">{{ formatDate(report.createdAt) }}</td>
                <td class="actions-cell">
                  <button class="btn btn-sm btn-danger" @click="resolve(report.id, 'Approve')" :disabled="resolving[report.id]">
                    {{ resolving[report.id] === 'Approve' ? 'Đang ẩn...' : 'Duyệt ẩn' }}
                  </button>
                  <button class="btn btn-sm btn-secondary" @click="resolve(report.id, 'Dismiss')" :disabled="resolving[report.id]">
                    {{ resolving[report.id] === 'Dismiss' ? 'Bỏ qua...' : 'Bỏ qua' }}
                  </button>
                </td>
              </tr>
            </tbody>
          </table>

          <!-- Mobile Card List -->
          <div class="reports-cards-mobile">
            <div v-for="report in reports" :key="report.id" class="report-mobile-card glass">
              <div class="report-mobile-header">
                <span>Bởi: <strong>{{ report.reportedBy }}</strong></span>
                <span class="report-mobile-date">{{ formatDate(report.createdAt) }}</span>
              </div>
              <div class="report-mobile-body">
                <p class="mobile-quote">“{{ report.commentContent }}”</p>
                <div class="mobile-reason">Lý do: <span class="reason-tag">{{ report.reason }}</span></div>
              </div>
              <div class="report-mobile-actions">
                <button class="btn btn-sm btn-danger" @click="resolve(report.id, 'Approve')" :disabled="resolving[report.id]">
                  {{ resolving[report.id] === 'Approve' ? '...' : 'Duyệt ẩn' }}
                </button>
                <button class="btn btn-sm btn-secondary" @click="resolve(report.id, 'Dismiss')" :disabled="resolving[report.id]">
                  {{ resolving[report.id] === 'Dismiss' ? '...' : 'Bỏ qua' }}
                </button>
              </div>
            </div>
          </div>
        </div>
      </section>
    </div>

    <!-- TAB 2: USER MANAGEMENT -->
    <div v-if="activeTab === 'users'" class="tab-content">
      <section class="section-container">
        <!-- Search & Filter Controls -->
        <div class="filter-bar glass">
          <form @submit.prevent="searchUsers" class="search-form">
            <input 
              v-model="userSearchQuery" 
              type="text" 
              placeholder="Tìm kiếm tài khoản (username, email)..." 
              class="search-input-field"
            />
            <button type="submit" class="btn btn-primary">Tìm kiếm</button>
          </form>
        </div>

        <div v-if="loadingUsers" class="loading-state">
          <div class="spinner"></div> Đang tải danh sách độc giả...
        </div>

        <div v-else-if="usersList.length === 0" class="empty-state glass">
          <div class="empty-icon">
            <span class="material-icons-round" style="font-size: 48px; color: var(--text-muted);">search</span>
          </div>
          <p>Không tìm thấy độc giả nào khớp với từ khóa tìm kiếm.</p>
        </div>

        <div v-else class="users-table-container glass">
          <!-- Desktop Users Table -->
          <table class="users-table">
            <thead>
              <tr>
                <th>Độc giả</th>
                <th>Email</th>
                <th>Ngày gia nhập</th>
                <th>Quyền hạn</th>
                <th>Trạng thái</th>
                <th class="actions-header">Thao tác</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="user in usersList" :key="user.id">
                <td class="user-cell">
                  <img :src="user.avatarUrl || 'https://api.dicebear.com/7.x/bottts/svg'" alt="avatar" class="user-avatar" />
                  <span class="user-name-text">{{ user.username }}</span>
                </td>
                <td>{{ user.email }}</td>
                <td class="report-date">{{ formatDate(user.createdAt) }}</td>
                <td>
                  <select 
                    v-model="user.role" 
                    class="role-select"
                    @change="changeUserRole(user, $event.target.value)"
                    :disabled="user.username === 'admin' || updatingRole[user.id]"
                  >
                    <option value="Admin">Admin</option>
                    <option value="Moderator">Moderator</option>
                    <option value="User">User</option>
                  </select>
                </td>
                <td>
                  <span :class="user.isBanned ? 'status-banned' : 'status-active'">
                    {{ user.isBanned ? 'Đang bị khóa' : 'Hoạt động' }}
                  </span>
                </td>
                <td class="actions-cell">
                  <button 
                    @click="toggleUserBan(user)" 
                    :class="user.isBanned ? 'btn-success' : 'btn-danger'" 
                    class="btn btn-sm btn-flex"
                    :disabled="user.username === 'admin' || togglingBan[user.id]"
                  >
                    <span class="material-icons-round" style="font-size: 16px;">{{ user.isBanned ? 'shield' : 'lock' }}</span>
                    <span>{{ togglingBan[user.id] ? 'Xử lý...' : (user.isBanned ? 'Mở khóa' : 'Khóa') }}</span>
                  </button>
                </td>
              </tr>
            </tbody>
          </table>

          <!-- Mobile Users List -->
          <div class="users-cards-mobile">
            <div v-for="user in usersList" :key="user.id" class="user-mobile-card glass" :class="{ 'banned-border': user.isBanned }">
              <div class="user-mobile-header">
                <div class="user-cell">
                  <img :src="user.avatarUrl || 'https://api.dicebear.com/7.x/bottts/svg'" alt="avatar" class="user-avatar" />
                  <span class="user-name-text"><strong>{{ user.username }}</strong></span>
                </div>
                <span :class="user.isBanned ? 'status-banned' : 'status-active'">
                  {{ user.isBanned ? 'Bị khóa' : 'Hoạt động' }}
                </span>
              </div>
              <div class="user-mobile-body">
                <div>Email: <span>{{ user.email }}</span></div>
                <div>Gia nhập: <span class="report-date">{{ formatDate(user.createdAt) }}</span></div>
                <div class="mobile-role-selector">
                  <span>Quyền: </span>
                  <select 
                    v-model="user.role" 
                    class="role-select"
                    @change="changeUserRole(user, $event.target.value)"
                    :disabled="user.username === 'admin' || updatingRole[user.id]"
                  >
                    <option value="Admin">Admin</option>
                    <option value="Moderator">Moderator</option>
                    <option value="User">User</option>
                  </select>
                </div>
              </div>
              <div class="user-mobile-actions">
                <button 
                  @click="toggleUserBan(user)" 
                  :class="user.isBanned ? 'btn-success' : 'btn-danger'" 
                  class="btn btn-sm btn-flex"
                  :disabled="user.username === 'admin' || togglingBan[user.id]"
                >
                  <span class="material-icons-round" style="font-size: 16px;">{{ user.isBanned ? 'shield' : 'lock' }}</span>
                  <span>{{ togglingBan[user.id] ? 'Xử lý...' : (user.isBanned ? 'Mở khóa' : 'Khóa tài khoản') }}</span>
                </button>
              </div>
            </div>
          </div>
        </div>

        <!-- Users Pagination -->
        <div v-if="usersTotalPages > 1" class="pagination-container">
          <button 
            @click="changeUsersPage(usersCurrentPage - 1)" 
            :disabled="usersCurrentPage === 1" 
            class="btn btn-secondary"
          >
            Trước
          </button>
          <span class="page-indicator">Trang {{ usersCurrentPage }} / {{ usersTotalPages }}</span>
          <button 
            @click="changeUsersPage(usersCurrentPage + 1)" 
            :disabled="usersCurrentPage === usersTotalPages" 
            class="btn btn-secondary"
          >
            Sau
          </button>
        </div>
      </section>
    </div>

    <!-- TAB 3: SYSTEM & SYNC -->
    <div v-if="activeTab === 'system'" class="tab-content">
      <div class="system-grid">
        <!-- Manual Sync Card -->
        <div class="system-card glass">
          <div class="system-card-header">
            <span class="system-card-icon">
              <span class="material-icons-round" style="font-size: 28px; color: var(--color-primary);">bolt</span>
            </span>
            <div>
              <h3>Đồng bộ chương mới</h3>
              <p>Yêu cầu hệ thống quét truyện mới thủ công</p>
            </div>
          </div>
          <div class="system-card-body">
            <p class="system-desc">
              Hệ thống quét chương mới tự động định kỳ mỗi 10 phút. Bằng cách nhấn nút bên dưới, bạn có thể buộc hệ thống chạy tiến trình quét ngay lập tức để đồng bộ hóa danh sách truyện mới nhất từ nguồn API chính (`otruyenapi.com`), đồng thời tự động gửi thông báo SignalR realtime tới các độc giả đang theo dõi.
            </p>
            <div class="sync-actions">
              <button 
                @click="triggerManualSync" 
                class="btn btn-primary btn-flex"
                :disabled="syncing"
              >
                <span class="material-icons-round" style="font-size: 18px;">{{ syncing ? 'sync' : 'bolt' }}</span>
                <span>{{ syncing ? 'Đang đồng bộ...' : 'Bắt đầu quét & đồng bộ' }}</span>
              </button>
            </div>
          </div>
        </div>
 
        <!-- Quick Configuration Card -->
        <div class="system-card glass">
          <div class="system-card-header">
            <span class="system-card-icon">
              <span class="material-icons-round" style="font-size: 28px; color: var(--color-secondary);">push_pin</span>
            </span>
            <div>
              <h3>Cấu hình ghim truyện</h3>
              <p>Quản lý truyện nổi bật trên trang chủ</p>
            </div>
          </div>
          <div class="system-card-body">
            <p class="system-desc">
              Chức năng quản lý ghim thủ công (Pin) các tác phẩm nổi tiếng lên Hero Banner đầu trang chủ đang được cập nhật ở phiên bản tiếp theo. Hiện tại hệ thống tự động ghim tác phẩm đứng đầu danh sách mới cập nhật để đảm bảo tính sinh động của giao diện.
            </p>
            <button class="btn btn-secondary btn-flex" disabled>
              <span class="material-icons-round" style="font-size: 16px;">settings</span>
              <span>Quản lý danh sách ghim (Sắp có)</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, onMounted, watch } from 'vue';
import { request } from '../services/api';
import { useNotificationsStore } from '../stores/notifications';

export default {
  name: 'AdminDashboardView',
  setup() {
    const notificationStore = useNotificationsStore();
    
    // Tab State
    const activeTab = ref('overview');

    // Tab 1: Stats & Reports States
    const stats = ref({
      totalUsers: 0,
      totalReads: 0,
      totalComments: 0,
      topFollowed: [],
      topRead: []
    });
    const reports = ref([]);
    const loadingReports = ref(true);
    const resolving = ref({});

    // Tab 2: User Management States
    const usersList = ref([]);
    const loadingUsers = ref(true);
    const userSearchQuery = ref('');
    const usersCurrentPage = ref(1);
    const usersTotalPages = ref(1);
    const updatingRole = ref({});
    const togglingBan = ref({});

    // Tab 3: System States
    const syncing = ref(false);

    // FETCHING METHODS
    const fetchStats = async () => {
      try {
        const data = await request('/dashboard/stats');
        stats.value = data;
      } catch (err) {
        console.error('Failed to fetch dashboard stats:', err);
      }
    };

    const fetchReports = async () => {
      loadingReports.value = true;
      try {
        const data = await request('/dashboard/reports');
        reports.value = data;
      } catch (err) {
        console.error('Failed to fetch reports:', err);
        notificationStore.addToast('Lỗi', 'Không thể lấy danh sách báo cáo.', 'danger');
      } finally {
        loadingReports.value = false;
      }
    };

    const fetchUsers = async () => {
      loadingUsers.value = true;
      try {
        const url = `/dashboard/users?page=${usersCurrentPage.value}&keyword=${encodeURIComponent(userSearchQuery.value)}`;
        const data = await request(url);
        usersList.value = data.items;
        usersCurrentPage.value = data.currentPage;
        usersTotalPages.value = data.totalPages;
      } catch (err) {
        console.error('Failed to fetch users list:', err);
        notificationStore.addToast('Lỗi', 'Không thể tải danh sách tài khoản.', 'danger');
      } finally {
        loadingUsers.value = false;
      }
    };

    // TAB 1 ACTIONS
    const resolve = async (reportId, action) => {
      resolving.value[reportId] = action;
      try {
        await request(`/dashboard/reports/${reportId}/resolve`, {
          method: 'POST',
          body: JSON.stringify({ action })
        });
        
        notificationStore.addToast(
          'Thành công',
          action === 'Approve' 
            ? 'Đã duyệt ẩn bình luận vi phạm vĩnh viễn.' 
            : 'Đã bỏ qua báo cáo và khôi phục bình luận.',
          action === 'Approve' ? 'success' : 'info'
        );

        reports.value = reports.value.filter(r => r.id !== reportId);
        await fetchStats();
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message || 'Thao tác xử lý thất bại.', 'danger');
      } finally {
        delete resolving.value[reportId];
      }
    };

    // TAB 2 ACTIONS
    const searchUsers = () => {
      usersCurrentPage.value = 1;
      fetchUsers();
    };

    const changeUsersPage = (page) => {
      if (page < 1 || page > usersTotalPages.value) return;
      usersCurrentPage.value = page;
      fetchUsers();
    };

    const changeUserRole = async (user, newRole) => {
      updatingRole.value[user.id] = true;
      try {
        await request(`/dashboard/users/${user.id}/role`, {
          method: 'POST',
          body: JSON.stringify({ newRole })
        });
        notificationStore.addToast('Thành công', `Đã cập nhật quyền cho tài khoản ${user.username} thành ${newRole}.`, 'success');
        user.role = newRole;
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message || 'Thay đổi quyền hạn thất bại.', 'danger');
        // Revert UI selection
        fetchUsers();
      } finally {
        delete updatingRole.value[user.id];
      }
    };

    const toggleUserBan = async (user) => {
      const confirmMsg = user.isBanned 
        ? `Mở khóa tài khoản độc giả ${user.username}?` 
        : `KHÓA tài khoản độc giả ${user.username}? Người dùng sẽ bị đăng xuất ngay lập tức và không thể đăng nhập lại.`;
      
      if (!confirm(confirmMsg)) return;

      togglingBan.value[user.id] = true;
      try {
        await request(`/dashboard/users/${user.id}/toggle-ban`, {
          method: 'POST'
        });
        
        user.isBanned = !user.isBanned;
        notificationStore.addToast(
          'Thành công', 
          user.isBanned 
            ? `Đã khóa tài khoản ${user.username}.` 
            : `Đã mở khóa tài khoản ${user.username}.`,
          user.isBanned ? 'warn' : 'success'
        );
        
        await fetchStats();
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message || 'Thao tác khóa/mở khóa thất bại.', 'danger');
      } finally {
        delete togglingBan.value[user.id];
      }
    };

    // TAB 3 ACTIONS
    const triggerManualSync = async () => {
      syncing.value = true;
      try {
        await request('/dashboard/sync-manga', { method: 'POST' });
        notificationStore.addToast(
          'Yêu cầu thành công', 
          'Tiến trình đồng bộ truyện & chapter mới đã được đẩy lên nền Hangfire. Hệ thống sẽ hoàn tất trong ít phút.', 
          'success'
        );
      } catch (err) {
        notificationStore.addToast('Thất bại', err.message || 'Không thể gửi yêu cầu đồng bộ.', 'danger');
      } finally {
        syncing.value = false;
      }
    };

    // FORMAT HELPERS
    const formatDate = (dateString) => {
      if (!dateString) return '';
      const date = new Date(dateString);
      return date.toLocaleString('vi-VN', {
        hour: '2-digit',
        minute: '2-digit',
        day: '2-digit',
        month: '2-digit',
        year: 'numeric'
      });
    };

    // Watchers for lazy loading tabs
    watch(activeTab, (newTab) => {
      if (newTab === 'overview') {
        fetchStats();
        fetchReports();
      } else if (newTab === 'users') {
        fetchUsers();
      }
    });

    onMounted(() => {
      fetchStats();
      fetchReports();
    });

    return {
      activeTab,
      stats,
      reports,
      loadingReports,
      resolving,
      usersList,
      loadingUsers,
      userSearchQuery,
      usersCurrentPage,
      usersTotalPages,
      updatingRole,
      togglingBan,
      syncing,
      resolve,
      searchUsers,
      changeUsersPage,
      changeUserRole,
      toggleUserBan,
      triggerManualSync,
      formatDate
    };
  }
};
</script>

<style scoped>
.admin-dashboard {
  padding-top: 1.5rem;
}

/* Tabs Navigation */
.tabs-header {
  display: flex;
  gap: 0.5rem;
  padding: 0.5rem;
  border-radius: var(--radius-md);
  margin-bottom: 2rem;
  border: 1px solid var(--border-color);
  background: var(--bg-card);
  width: fit-content;
}

.tab-btn {
  padding: 0.6rem 1.2rem;
  border-radius: var(--radius-sm);
  font-weight: 600;
  font-size: 0.9rem;
  color: var(--text-muted);
  cursor: pointer;
  transition: var(--transition-fast);
}

.tab-btn:hover {
  color: var(--text-main);
  background: var(--bg-card-hover);
}

.tab-btn.active {
  color: #FFFFFF;
  background: var(--color-primary);
}

/* Stats Grid */
.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
  gap: 1.25rem;
  margin-bottom: 2.5rem;
}

.stat-card {
  display: flex;
  align-items: center;
  gap: 1.25rem;
  padding: 1.5rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border-color);
  background: var(--bg-card);
  box-shadow: var(--shadow-main);
  transition: var(--transition-main);
}

.stat-card:hover {
  transform: translateY(-4px);
  border-color: var(--color-primary);
  box-shadow: 0 12px 20px -5px rgba(0, 0, 0, 0.15);
}

.stat-icon {
  width: 54px;
  height: 54px;
  border-radius: var(--radius-md);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 1.75rem;
  background: var(--bg-input);
}

.users-icon { color: var(--color-secondary); background: rgba(59, 130, 246, 0.1); }
.reads-icon { color: var(--color-success); background: rgba(16, 185, 129, 0.1); }
.comments-icon { color: var(--color-primary); background: rgba(139, 92, 246, 0.1); }
.reports-icon { color: var(--color-danger); background: rgba(239, 68, 68, 0.1); }

.stat-info h3 {
  font-size: 0.85rem;
  font-weight: 500;
  color: var(--text-muted);
  margin-bottom: 0.25rem;
  text-transform: uppercase;
  letter-spacing: 0.5px;
}

.stat-value {
  font-size: 1.75rem;
  font-weight: 800;
  color: var(--text-main);
  line-height: 1.2;
}

/* Ranking Section */
.ranking-section {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(320px, 1fr));
  gap: 1.5rem;
  margin-bottom: 3rem;
}

.ranking-card {
  padding: 1.5rem;
  border-radius: var(--radius-lg);
  border: 1px solid var(--border-color);
  background: var(--bg-card);
}

.ranking-title {
  font-size: 1.1rem;
  font-weight: 700;
  margin-bottom: 1.25rem;
  color: var(--text-main);
  border-bottom: 2px solid var(--border-color);
  padding-bottom: 0.5rem;
}

.rank-item {
  display: flex;
  align-items: center;
  padding: 0.75rem 0.5rem;
  border-bottom: 1px solid var(--border-color);
  gap: 1rem;
  transition: var(--transition-fast);
}

.rank-item:last-child { border-bottom: none; }
.rank-item:hover { background-color: var(--bg-card-hover); border-radius: var(--radius-sm); }

.rank-number {
  width: 26px;
  height: 26px;
  border-radius: 50%;
  background: var(--bg-input);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 0.85rem;
  font-weight: 700;
  color: var(--text-muted);
  flex-shrink: 0;
}

.rank-1 { background: linear-gradient(135deg, #FCD34D, #F59E0B); color: #78350F; }
.rank-2 { background: linear-gradient(135deg, #E5E7EB, #9CA3AF); color: #374151; }
.rank-3 { background: linear-gradient(135deg, #FDBA74, #CA8A04); color: #7C2D12; }

.rank-name {
  flex-grow: 1;
  font-weight: 600;
  font-size: 0.95rem;
  color: var(--text-main);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
.rank-name:hover { color: var(--color-primary); }
.rank-count { font-size: 0.85rem; color: var(--color-primary); font-weight: 700; flex-shrink: 0; }

/* Filter & Search Bar */
.filter-bar {
  padding: 1rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border-color);
  background: var(--bg-card);
  margin-bottom: 1.5rem;
}

.search-form {
  display: flex;
  gap: 0.75rem;
}

.search-input-field {
  flex-grow: 1;
  background-color: var(--bg-input);
  border: 1px solid transparent;
  padding: 0.6rem 1rem;
  border-radius: var(--radius-md);
  color: var(--text-main);
  transition: var(--transition-main);
}

.search-input-field:focus {
  border-color: var(--color-primary);
  background-color: var(--bg-card);
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.15);
}

/* User & Report Tables */
.reports-table-container, .users-table-container {
  border-radius: var(--radius-lg);
  border: 1px solid var(--border-color);
  background: var(--bg-card);
  overflow: hidden;
  box-shadow: var(--shadow-main);
}

.reports-table, .users-table {
  width: 100%;
  border-collapse: collapse;
  text-align: left;
}

.reports-table th, .reports-table td,
.users-table th, .users-table td {
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--border-color);
}

.reports-table th, .users-table th {
  background-color: var(--bg-card-hover);
  color: var(--text-muted);
  font-size: 0.8rem;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.5px;
}

.reports-table tr:last-child td, .users-table tr:last-child td {
  border-bottom: none;
}

.reports-table tr:hover td, .users-table tr:hover td {
  background-color: rgba(139, 92, 246, 0.02);
}

.user-cell {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.user-avatar {
  width: 32px;
  height: 32px;
  border-radius: 50%;
  object-fit: cover;
  background-color: var(--bg-input);
}

.user-name-text {
  font-weight: 600;
  color: var(--text-main);
}

.role-select {
  padding: 0.35rem 0.5rem;
  border-radius: var(--radius-sm);
  background: var(--bg-input);
  color: var(--text-main);
  border: 1px solid var(--border-color);
  font-weight: 500;
  cursor: pointer;
}

.status-active {
  color: var(--color-success);
  font-weight: 600;
  font-size: 0.85rem;
}

.status-banned {
  color: var(--color-danger);
  font-weight: 600;
  font-size: 0.85rem;
}

/* System sync styling */
.system-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(350px, 1fr));
  gap: 1.5rem;
}

.system-card {
  padding: 1.75rem;
  border-radius: var(--radius-lg);
  border: 1px solid var(--border-color);
  background: var(--bg-card);
  box-shadow: var(--shadow-main);
}

.system-card-header {
  display: flex;
  align-items: center;
  gap: 1.25rem;
  margin-bottom: 1.25rem;
}

.system-card-icon {
  font-size: 2.25rem;
  width: 60px;
  height: 60px;
  display: flex;
  align-items: center;
  justify-content: center;
  background-color: rgba(139, 92, 246, 0.1);
  color: var(--color-primary);
  border-radius: var(--radius-md);
}

.system-card-header h3 {
  font-size: 1.15rem;
  font-weight: 700;
  color: var(--text-main);
}

.system-card-header p {
  font-size: 0.8rem;
  color: var(--text-muted);
}

.system-desc {
  font-size: 0.9rem;
  line-height: 1.6;
  color: var(--text-muted);
  margin-bottom: 1.75rem;
}

/* Other shared elements */
.section-subtitle { font-size: 1.25rem; font-weight: 800; margin-bottom: 1.25rem; color: var(--text-main); }
.reported-by { color: var(--text-main); font-size: 0.9rem; }
.comment-content { max-width: 350px; }
.quote { font-style: italic; color: var(--text-main); font-size: 0.9rem; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; }
.reason-tag { background: rgba(239, 68, 68, 0.1); color: var(--color-danger); font-size: 0.75rem; font-weight: 600; padding: 0.2rem 0.5rem; border-radius: var(--radius-sm); display: inline-block; }
.report-date { font-size: 0.8rem; color: var(--text-muted); }
.actions-cell { display: flex; gap: 0.5rem; }
.btn-sm { padding: 0.35rem 0.75rem; font-size: 0.8rem; border-radius: var(--radius-sm); }
.loading-state, .empty-state { display: flex; flex-direction: column; align-items: center; justify-content: center; padding: 3rem 1.5rem; text-align: center; border-radius: var(--radius-lg); border: 1px solid var(--border-color); background: var(--bg-card); }
.empty-icon { font-size: 3rem; margin-bottom: 1rem; }
.empty-state p { color: var(--text-muted); font-weight: 500; }
.spinner { width: 30px; height: 30px; border: 3px solid var(--border-color); border-top-color: var(--color-primary); border-radius: 50%; animation: spin 1s linear infinite; margin-bottom: 1rem; }

@keyframes spin { to { transform: rotate(360deg); } }

.reports-cards-mobile, .users-cards-mobile { display: none; }

/* Pagination style */
.pagination-container {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 1.5rem;
  margin-top: 2rem;
}
.page-indicator {
  font-weight: 600;
  font-size: 0.9rem;
}

/* RESPONSIVE SCALES */
@media (max-width: 992px) {
  .reports-table, .users-table { display: none; }
  
  .reports-cards-mobile, .users-cards-mobile {
    display: flex;
    flex-direction: column;
    gap: 1rem;
    padding: 1rem;
  }

  .report-mobile-card, .user-mobile-card {
    border: 1px solid var(--border-color);
    background: var(--bg-card);
    border-radius: var(--radius-md);
    padding: 1rem;
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
  }

  .banned-border {
    border-color: var(--color-danger) !important;
  }

  .report-mobile-header, .user-mobile-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    font-size: 0.8rem;
    border-bottom: 1px solid var(--border-color);
    padding-bottom: 0.5rem;
  }

  .report-mobile-date { color: var(--text-muted); }
  .mobile-quote { font-style: italic; font-size: 0.9rem; color: var(--text-main); margin-bottom: 0.5rem; }
  .mobile-reason { font-size: 0.8rem; color: var(--text-muted); }
  
  .user-mobile-body {
    display: flex;
    flex-direction: column;
    gap: 0.35rem;
    font-size: 0.85rem;
    color: var(--text-muted);
  }

  .user-mobile-body span {
    color: var(--text-main);
  }

  .mobile-role-selector {
    display: flex;
    align-items: center;
    gap: 0.5rem;
  }

  .report-mobile-actions, .user-mobile-actions {
    display: flex;
    gap: 0.5rem;
    justify-content: flex-end;
    border-top: 1px solid var(--border-color);
    padding-top: 0.75rem;
  }
}

@media (max-width: 576px) {
  .tabs-header {
    width: 100%;
    overflow-x: auto;
    scrollbar-width: none;
  }
  .tabs-header::-webkit-scrollbar {
    display: none;
  }
  .tab-btn {
    white-space: nowrap;
    flex: 1;
    text-align: center;
    padding: 0.5rem 0.75rem;
    font-size: 0.8rem;
  }
  .system-grid {
    grid-template-columns: 1fr;
  }
}
</style>
