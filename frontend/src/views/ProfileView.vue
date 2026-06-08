<template>
  <div class="container page-fade">
    <h1 class="section-title" style="margin-top: 1rem;">
      <span class="title-left-flex">
        <span class="material-icons-round section-title-icon">account_circle</span>
        Hồ Sơ Của Tôi
      </span>
    </h1>

    <div class="profile-layout">
      <!-- Profile Sidebar (User summary card) -->
      <div class="profile-sidebar">
        <div class="user-summary-card">
          <div class="user-avatar-wrapper">
            <img :src="currentUser.avatarUrl || defaultAvatar" :alt="currentUser.displayName" class="user-avatar-img" />
            <div class="user-level-badge">Cấp {{ currentUser.level || 1 }}</div>
          </div>
          <h2 class="user-display-name">{{ currentUser.displayName || currentUser.username }}</h2>
          <p class="user-username">@{{ currentUser.username }}</p>
          <p class="user-bio-text">{{ currentUser.bio || 'Chưa có tiểu sử giới thiệu.' }}</p>
          <div class="user-joined-date">
            <span class="material-icons-round font-icon-sm">calendar_month</span>
            <span>Tham gia: {{ formatJoinedDate(currentUser.createdAt) }}</span>
          </div>
        </div>

        <!-- Tab control navigation -->
        <div class="profile-tabs-nav">
          <button 
            v-for="tab in tabs" 
            :key="tab.id"
            @click="activeTab = tab.id"
            class="tab-nav-btn"
            :class="{ active: activeTab === tab.id }"
          >
            <span class="material-icons-round tab-nav-icon">{{ tab.icon }}</span>
            <span>{{ tab.name }}</span>
          </button>
        </div>
      </div>

      <!-- Profile Content Area -->
      <div class="profile-content-card">
        <!-- Tab 1: Profile Info -->
        <div v-if="activeTab === 'info'" class="tab-pane">
          <h3 class="tab-pane-title">Thông tin cá nhân</h3>
          <form @submit.prevent="saveProfile" class="form-container">
            <div class="form-group">
              <label for="display-name">Tên hiển thị</label>
              <input 
                id="display-name"
                v-model="profileForm.displayName" 
                type="text" 
                placeholder="Nhập tên hiển thị..." 
                class="form-input" 
                required
              />
            </div>
            
            <div class="form-group">
              <label>Chọn ảnh đại diện</label>
              <div class="avatar-presets-grid">
                <div 
                  v-for="preset in avatarPresets" 
                  :key="preset" 
                  class="avatar-preset-item"
                  :class="{ selected: profileForm.avatarUrl === preset }"
                  @click="profileForm.avatarUrl = preset"
                >
                  <img :src="preset" alt="Avatar preset" class="preset-img" />
                </div>
              </div>
              <div class="form-group mt-3">
                <label for="custom-avatar" style="font-size: 0.85rem; color: var(--text-muted);">Hoặc đường dẫn ảnh tùy chỉnh</label>
                <input 
                  id="custom-avatar"
                  v-model="profileForm.avatarUrl" 
                  type="text" 
                  placeholder="Nhập URL ảnh đại diện..." 
                  class="form-input" 
                />
              </div>
            </div>

            <div class="form-group">
              <label for="bio">Tiểu sử ngắn</label>
              <textarea 
                id="bio"
                v-model="profileForm.bio" 
                placeholder="Viết vài dòng giới thiệu về bản thân..." 
                class="form-input form-textarea"
                rows="4"
              ></textarea>
            </div>

            <button type="submit" class="btn btn-primary" :disabled="savingProfile">
              {{ savingProfile ? 'Đang lưu...' : 'Lưu thay đổi' }}
            </button>
          </form>
        </div>

        <!-- Tab 2: Reader Preferences -->
        <div v-if="activeTab === 'preferences'" class="tab-pane">
          <h3 class="tab-pane-title">Cấu hình trải nghiệm đọc</h3>
          <form @submit.prevent="savePreferences" class="form-container">
            <div class="form-group">
              <label for="orientation">Hướng cuộn chương</label>
              <select id="orientation" v-model="prefForm.readerOrientation" class="form-input select-input">
                <option value="vertical">Cuộn dọc (Webtoon)</option>
                <option value="horizontal">Lật trang ngang (Truyền thống)</option>
              </select>
              <p class="input-desc">Quyết định cách các trang ảnh chương truyện hiển thị mặc định trong trình đọc.</p>
            </div>

            <div class="settings-toggle-group">
              <div class="toggle-row">
                <div class="toggle-info">
                  <span class="toggle-label">Zen Mode mặc định</span>
                  <p class="toggle-desc">Tự động ẩn các thanh công cụ khi bạn bắt đầu đọc truyện.</p>
                </div>
                <label class="switch-label">
                  <input type="checkbox" v-model="prefForm.zenModeDefault" class="toggle-checkbox" />
                  <span class="toggle-slider"></span>
                </label>
              </div>

              <div class="toggle-row">
                <div class="toggle-info">
                  <span class="toggle-label">Nhận thông báo chương mới</span>
                  <p class="toggle-desc">Gửi thông báo đẩy khi các bộ truyện bạn theo dõi cập nhật chương mới.</p>
                </div>
                <label class="switch-label">
                  <input type="checkbox" v-model="prefForm.notificationEnabled" class="toggle-checkbox" />
                  <span class="toggle-slider"></span>
                </label>
              </div>
            </div>

            <button type="submit" class="btn btn-primary mt-4" :disabled="savingPref">
              {{ savingPref ? 'Đang lưu...' : 'Lưu cấu hình' }}
            </button>
          </form>
        </div>

        <!-- Tab 3: Achievements & Badges -->
        <div v-if="activeTab === 'achievements'" class="tab-pane">
          <h3 class="tab-pane-title">Cấp độ & Danh hiệu</h3>
          <div class="xp-progress-section">
            <div class="xp-metrics">
              <span class="xp-level-text">Cấp Độ {{ currentUser.level || 1 }}</span>
              <span class="xp-value-text">{{ currentXpProgress }} / 100 XP để lên cấp tiếp theo</span>
            </div>
            <div class="xp-progress-bar-bg">
              <div class="xp-progress-bar-fill" :style="{ width: currentXpProgress + '%' }"></div>
            </div>
            <p class="xp-hint">Nhận +10 XP cho mỗi chương truyện hoàn thành và +5 XP cho mỗi lượt bình luận/thảo luận!</p>
          </div>

          <h4 class="sub-pane-title mt-6">Danh hiệu đã mở khóa</h4>
          <div class="badges-grid">
            <div 
              v-for="badge in badgeList" 
              :key="badge.id" 
              class="badge-card"
              :class="{ locked: !hasBadge(badge.id) }"
            >
              <div class="badge-icon-wrapper">
                <span class="material-icons-round badge-icon">{{ badge.icon }}</span>
              </div>
              <div class="badge-info">
                <h5 class="badge-name">{{ badge.name }}</h5>
                <p class="badge-desc">{{ badge.desc }}</p>
                <span class="badge-status-tag" :class="hasBadge(badge.id) ? 'tag-unlocked' : 'tag-locked'">
                  {{ hasBadge(badge.id) ? 'Đã đạt' : 'Chưa đạt' }}
                </span>
              </div>
            </div>
          </div>
        </div>

        <!-- Tab 4: Security -->
        <div v-if="activeTab === 'security'" class="tab-pane">
          <h3 class="tab-pane-title">Mật khẩu & Thiết bị</h3>
          
          <form @submit.prevent="savePassword" class="form-container border-bottom pb-5 mb-5">
            <h4 class="sub-pane-title">Thay đổi mật khẩu</h4>
            <div class="form-group">
              <label for="current-pass">Mật khẩu hiện tại</label>
              <input 
                id="current-pass"
                v-model="passwordForm.currentPassword" 
                type="password" 
                placeholder="Nhập mật khẩu hiện tại..." 
                class="form-input" 
                required
              />
            </div>
            <div class="form-group">
              <label for="new-pass">Mật khẩu mới</label>
              <input 
                id="new-pass"
                v-model="passwordForm.newPassword" 
                type="password" 
                placeholder="Nhập mật khẩu mới..." 
                class="form-input" 
                required
              />
            </div>
            <div class="form-group">
              <label for="confirm-pass">Xác nhận mật khẩu mới</label>
              <input 
                id="confirm-pass"
                v-model="passwordForm.confirmPassword" 
                type="password" 
                placeholder="Xác nhận mật khẩu mới..." 
                class="form-input" 
                required
              />
            </div>

            <button type="submit" class="btn btn-primary" :disabled="savingPassword">
              {{ savingPassword ? 'Đang đổi...' : 'Cập nhật mật khẩu' }}
            </button>
          </form>

          <div class="session-management-section">
            <h4 class="sub-pane-title text-danger">Quản lý thiết bị đăng nhập</h4>
            <p class="input-desc mb-4">Bạn có thể hủy toàn bộ phiên đăng nhập của tài khoản này trên các trình duyệt/thiết bị khác đề phòng bị rò rỉ thông tin đăng nhập.</p>
            <button @click="revokeOtherSessions" class="btn btn-danger btn-flex" :disabled="revoking">
              <span class="material-icons-round">devices_other</span>
              {{ revoking ? 'Đang hủy...' : 'Đăng xuất khỏi thiết bị khác' }}
            </button>
          </div>
        </div>

        <!-- Tab 5: Activity History -->
        <div v-if="activeTab === 'activity'" class="tab-pane">
          <h3 class="tab-pane-title">Lịch sử hoạt động</h3>

          <div class="activity-section mb-6">
            <h4 class="sub-pane-title">Dữ liệu đọc truyện</h4>
            <p class="input-desc mb-4">Xóa toàn bộ lịch sử đọc truyện của bạn khỏi hệ thống. Hành động này không thể hoàn tác.</p>
            <button @click="clearAllHistory" class="btn btn-danger btn-flex" :disabled="clearingHistory">
              <span class="material-icons-round">delete_sweep</span>
              {{ clearingHistory ? 'Đang xóa...' : 'Xóa toàn bộ lịch sử đọc' }}
            </button>
          </div>

          <div class="comments-history-section border-top pt-5">
            <h4 class="sub-pane-title">Lịch sử bình luận của bạn</h4>
            
            <div v-if="loadingComments" class="loading-inline py-4">
              <div class="spinner spinner-sm"></div>
              <span>Đang tải bình luận...</span>
            </div>
            
            <div v-else-if="commentHistory.length === 0" class="no-history-inline">
              Bạn chưa đăng bình luận nào trên hệ thống.
            </div>

            <div v-else class="user-comments-list">
              <div 
                v-for="cmt in commentHistory" 
                :key="cmt.id" 
                class="user-comment-row"
                @click="goToComic(cmt.mangaSlug)"
              >
                <div class="user-comment-header">
                  <span class="user-comment-manga">{{ cmt.mangaName }}</span>
                  <span class="user-comment-date">{{ formatCommentDate(cmt.createdAt) }}</span>
                </div>
                <p class="user-comment-content">"{{ cmt.content }}"</p>
                <span class="click-to-view">Nhấp để xem chi tiết truyện</span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, computed, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useAuthStore } from '../stores/auth';
import { useNotificationsStore } from '../stores/notifications';

export default {
  name: 'ProfileView',
  setup() {
    const authStore = useAuthStore();
    const notificationStore = useNotificationsStore();
    const router = useRouter();

    const activeTab = ref('info');
    const savingProfile = ref(false);
    const savingPref = ref(false);
    const savingPassword = ref(false);
    const revoking = ref(false);
    const clearingHistory = ref(false);
    const loadingComments = ref(false);
    const commentHistory = ref([]);

    const defaultAvatar = 'https://api.dicebear.com/7.x/bottts/svg?seed=HTruyen';

    const tabs = [
      { id: 'info', name: 'Hồ sơ', icon: 'person' },
      { id: 'preferences', name: 'Cài đặt đọc', icon: 'settings' },
      { id: 'achievements', name: 'Thành tích', icon: 'workspace_premium' },
      { id: 'security', name: 'Bảo mật', icon: 'lock' },
      { id: 'activity', name: 'Hoạt động', icon: 'history' }
    ];

    const avatarPresets = [
      'https://api.dicebear.com/7.x/adventurer/svg?seed=Felix',
      'https://api.dicebear.com/7.x/adventurer/svg?seed=Aneka',
      'https://api.dicebear.com/7.x/bottts/svg?seed=Whiskers',
      'https://api.dicebear.com/7.x/avataaars/svg?seed=Jack',
      'https://api.dicebear.com/7.x/avataaars/svg?seed=Lilly',
      'https://api.dicebear.com/7.x/lorelei/svg?seed=Coco',
      'https://api.dicebear.com/7.x/lorelei/svg?seed=Mimi',
      'https://api.dicebear.com/7.x/fun-emoji/svg?seed=Happy'
    ];

    const badgeList = [
      { id: 'doc-gia-moi', name: 'Độc Giả Mới', desc: 'Đọc thành công 1 chương truyện đầu tiên.', icon: 'child_care' },
      { id: 'doc-gia-tre', name: 'Độc Giả Trẻ', desc: 'Đọc thành công ít nhất 10 chương truyện.', icon: 'menu_book' },
      { id: 'mot-sach', name: 'Mọt Sách', desc: 'Đọc thành công 50 chương truyện trở lên.', icon: 'auto_stories' },
      { id: 'nguoi-phat-ngon', name: 'Người Phát Ngôn', desc: 'Gửi thành công bình luận hoặc phản hồi đầu tiên.', icon: 'chat_bubble_outline' },
      { id: 'binh-luan-tich-cuc', name: 'Người Thảo Luận', desc: 'Gửi từ 10 bình luận/phản hồi trở lên.', icon: 'forum' }
    ];

    // Profile Edit Forms
    const profileForm = ref({
      displayName: '',
      avatarUrl: '',
      bio: ''
    });

    const prefForm = ref({
      readerOrientation: 'vertical',
      zenModeDefault: false,
      notificationEnabled: true
    });

    const passwordForm = ref({
      currentPassword: '',
      newPassword: '',
      confirmPassword: ''
    });

    const currentUser = computed(() => authStore.user || {});

    const currentXpProgress = computed(() => {
      const xp = currentUser.value.experiencePoints || 0;
      return xp % 100;
    });

    const hasBadge = (badgeId) => {
      if (!currentUser.value.badges) return false;
      const userBadges = currentUser.value.badges.split(',');
      return userBadges.includes(badgeId);
    };

    const formatJoinedDate = (dateString) => {
      if (!dateString) return '';
      const date = new Date(dateString);
      return date.toLocaleDateString('vi-VN', { year: 'numeric', month: 'long', day: 'numeric' });
    };

    const formatCommentDate = (dateString) => {
      const date = new Date(dateString);
      return date.toLocaleDateString('vi-VN', { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit' });
    };

    // Load initial data
    const syncFormWithStore = () => {
      if (authStore.user) {
        profileForm.value.displayName = authStore.user.displayName || authStore.user.username;
        profileForm.value.avatarUrl = authStore.user.avatarUrl || '';
        profileForm.value.bio = authStore.user.bio || '';

        prefForm.value.readerOrientation = authStore.user.readerOrientation || 'vertical';
        prefForm.value.zenModeDefault = authStore.user.zenModeDefault || false;
        prefForm.value.notificationEnabled = authStore.user.notificationEnabled !== false;
      }
    };

    const saveProfile = async () => {
      savingProfile.value = true;
      try {
        await authStore.updateProfile(
          profileForm.value.displayName,
          profileForm.value.avatarUrl,
          profileForm.value.bio
        );
        notificationStore.addToast('Thành công', 'Đã cập nhật thông tin cá nhân.', 'success');
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message, 'danger');
      } finally {
        savingProfile.value = false;
      }
    };

    const savePreferences = async () => {
      savingPref.value = true;
      try {
        await authStore.updatePreferences(
          prefForm.value.readerOrientation,
          prefForm.value.zenModeDefault,
          false,
          prefForm.value.notificationEnabled
        );
        notificationStore.addToast('Thành công', 'Đã lưu cài đặt đọc truyện.', 'success');
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message, 'danger');
      } finally {
        savingPref.value = false;
      }
    };

    const savePassword = async () => {
      if (passwordForm.value.newPassword !== passwordForm.value.confirmPassword) {
        notificationStore.addToast('Lỗi', 'Mật khẩu xác nhận không khớp.', 'danger');
        return;
      }

      savingPassword.value = true;
      try {
        await authStore.changePassword(
          passwordForm.value.currentPassword,
          passwordForm.value.newPassword
        );
        notificationStore.addToast('Thành công', 'Đã thay đổi mật khẩu tài khoản.', 'success');
        passwordForm.value.currentPassword = '';
        passwordForm.value.newPassword = '';
        passwordForm.value.confirmPassword = '';
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message, 'danger');
      } finally {
        savingPassword.value = false;
      }
    };

    const revokeOtherSessions = async () => {
      if (confirm('Bạn có chắc chắn muốn đăng xuất tài khoản trên tất cả các trình duyệt hoặc thiết bị khác không?')) {
        revoking.value = true;
        try {
          await authStore.revokeSessions();
          notificationStore.addToast('Thành công', 'Đã đăng xuất toàn bộ thiết bị khác.', 'success');
        } catch (err) {
          notificationStore.addToast('Lỗi', err.message, 'danger');
        } finally {
          revoking.value = false;
        }
      }
    };

    const clearAllHistory = async () => {
      if (confirm('Bạn có chắc chắn muốn xóa toàn bộ lịch sử đọc truyện của mình? Thao tác này sẽ dọn sạch danh sách lịch sử.')) {
        clearingHistory.value = true;
        try {
          await authStore.deleteHistory();
          notificationStore.addToast('Thành công', 'Đã dọn sạch lịch sử đọc truyện.', 'success');
        } catch (err) {
          notificationStore.addToast('Lỗi', err.message, 'danger');
        } finally {
          clearingHistory.value = false;
        }
      }
    };

    const fetchComments = async () => {
      loadingComments.value = true;
      try {
        const data = await authStore.fetchCommentHistory();
        commentHistory.value = data;
      } catch (err) {
        console.error(err);
      } finally {
        loadingComments.value = false;
      }
    };

    const goToComic = (slug) => {
      router.push({ name: 'Detail', params: { slug } });
    };

    onMounted(async () => {
      if (!authStore.isAuthenticated) {
        router.push('/login');
        return;
      }
      try {
        await authStore.fetchProfile();
      } catch (err) {
        console.error('Failed to sync profile on load', err);
      }
      syncFormWithStore();
      fetchComments();
    });

    return {
      activeTab,
      tabs,
      avatarPresets,
      badgeList,
      profileForm,
      prefForm,
      passwordForm,
      currentUser,
      currentXpProgress,
      hasBadge,
      formatJoinedDate,
      formatCommentDate,
      savingProfile,
      savingPref,
      savingPassword,
      revoking,
      clearingHistory,
      loadingComments,
      commentHistory,
      defaultAvatar,
      saveProfile,
      savePreferences,
      savePassword,
      revokeOtherSessions,
      clearAllHistory,
      goToComic
    };
  }
};
</script>

<style scoped>
.profile-layout {
  display: grid;
  grid-template-columns: 300px 1fr;
  gap: 2rem;
  margin-top: 1.5rem;
  align-items: start;
}

.profile-sidebar {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}

.user-summary-card {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-lg);
  padding: 2rem 1.5rem;
  text-align: center;
  box-shadow: var(--shadow-main);
  display: flex;
  flex-direction: column;
  align-items: center;
}

.user-avatar-wrapper {
  position: relative;
  margin-bottom: 1.25rem;
}

.user-avatar-img {
  width: 110px;
  height: 110px;
  border-radius: 50%;
  border: 3px solid var(--color-primary);
  background-color: var(--bg-input);
  object-fit: cover;
  padding: 4px;
}

.user-level-badge {
  position: absolute;
  bottom: -5px;
  background: linear-gradient(135deg, var(--color-primary), var(--color-secondary));
  color: #FFFFFF;
  font-size: 0.72rem;
  font-weight: 800;
  padding: 0.2rem 0.6rem;
  border-radius: var(--radius-full);
  box-shadow: 0 2px 5px rgba(0,0,0,0.2);
}

.user-display-name {
  font-size: 1.25rem;
  font-weight: 800;
  color: var(--text-main);
  line-height: 1.2;
}

.user-username {
  font-size: 0.85rem;
  color: var(--text-muted);
  font-weight: 500;
  margin-bottom: 0.75rem;
}

.user-bio-text {
  font-size: 0.85rem;
  color: var(--text-muted);
  line-height: 1.4;
  margin-bottom: 1.25rem;
  text-align: center;
  width: 100%;
}

.user-joined-date {
  font-size: 0.75rem;
  color: var(--text-muted);
  display: flex;
  align-items: center;
  gap: 4px;
}

.font-icon-sm {
  font-size: 14px !important;
}

.profile-tabs-nav {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-lg);
  padding: 0.5rem;
  box-shadow: var(--shadow-main);
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.tab-nav-btn {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 0.75rem 1rem;
  border-radius: var(--radius-md);
  color: var(--text-muted);
  font-weight: 600;
  font-size: 0.9rem;
  cursor: pointer;
  transition: var(--transition-fast);
  text-align: left;
}

.tab-nav-btn:hover {
  background-color: var(--bg-input);
  color: var(--text-main);
}

.tab-nav-btn.active {
  background-color: var(--color-primary);
  color: #FFFFFF;
}

.tab-nav-icon {
  font-size: 20px !important;
}

.profile-content-card {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-lg);
  padding: 2rem;
  box-shadow: var(--shadow-main);
  min-height: 480px;
}

.tab-pane-title {
  font-size: 1.25rem;
  font-weight: 800;
  margin-bottom: 1.5rem;
  border-bottom: 1px solid var(--border-color);
  padding-bottom: 0.75rem;
}

.sub-pane-title {
  font-size: 1.05rem;
  font-weight: 700;
  margin-bottom: 1rem;
}

.form-container {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.form-group label {
  font-weight: 600;
  font-size: 0.9rem;
}

.form-input {
  background-color: var(--bg-input);
  border: 1px solid transparent;
  padding: 0.7rem 1rem;
  border-radius: var(--radius-md);
  color: var(--text-main);
  transition: var(--transition-main);
  width: 100%;
}

.form-input:focus {
  background-color: var(--bg-card);
  border-color: var(--color-primary);
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.15);
}

.form-textarea {
  resize: vertical;
  font-family: inherit;
}

.select-input {
  cursor: pointer;
  appearance: none;
  background-image: url("data:image/svg+xml;charset=utf-8,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%239CA3AF' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpolyline points='6 9 12 15 18 9'/%3E%3C/svg%3E");
  background-repeat: no-repeat;
  background-position: right 1rem center;
  background-size: 1.2em;
}

.input-desc {
  font-size: 0.8rem;
  color: var(--text-muted);
}

.avatar-presets-grid {
  display: grid;
  grid-template-columns: repeat(8, 1fr);
  gap: 0.5rem;
  margin-top: 0.5rem;
}

.avatar-preset-item {
  border: 2px solid transparent;
  border-radius: 50%;
  padding: 2px;
  cursor: pointer;
  transition: var(--transition-fast);
  background-color: var(--bg-input);
}

.avatar-preset-item:hover {
  transform: scale(1.1);
  border-color: var(--border-color);
}

.avatar-preset-item.selected {
  border-color: var(--color-primary);
  background-color: rgba(139, 92, 246, 0.1);
}

.preset-img {
  width: 100%;
  height: auto;
  border-radius: 50%;
}

.settings-toggle-group {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}

.toggle-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0.5rem 0;
}

.toggle-info {
  display: flex;
  flex-direction: column;
  gap: 2px;
  max-width: 80%;
}

.toggle-label {
  font-weight: 600;
  font-size: 0.95rem;
}

.toggle-desc {
  font-size: 0.8rem;
  color: var(--text-muted);
}

/* Switch styling */
.switch-label {
  position: relative;
  display: inline-block;
  width: 44px;
  height: 24px;
  flex-shrink: 0;
}

.toggle-checkbox {
  opacity: 0;
  width: 0;
  height: 0;
}

.toggle-slider {
  position: absolute;
  cursor: pointer;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background-color: var(--bg-input);
  transition: .3s;
  border-radius: 24px;
  border: 1px solid var(--border-color);
}

.toggle-slider:before {
  position: absolute;
  content: "";
  height: 16px;
  width: 16px;
  left: 3px;
  bottom: 3px;
  background-color: var(--text-muted);
  transition: .3s;
  border-radius: 50%;
}

.toggle-checkbox:checked + .toggle-slider {
  background-color: var(--color-primary);
  border-color: var(--color-primary);
}

.toggle-checkbox:checked + .toggle-slider:before {
  transform: translateX(20px);
  background-color: #FFFFFF;
}

/* XP level section */
.xp-progress-section {
  background-color: var(--bg-input);
  border-radius: var(--radius-md);
  padding: 1.5rem;
  border: 1px solid var(--border-color);
}

.xp-metrics {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.75rem;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.xp-level-text {
  font-weight: 800;
  font-size: 1.1rem;
  color: var(--color-primary);
}

.xp-value-text {
  font-size: 0.85rem;
  font-weight: 600;
  color: var(--text-muted);
}

.xp-progress-bar-bg {
  width: 100%;
  height: 10px;
  background-color: var(--bg-card);
  border-radius: var(--radius-full);
  overflow: hidden;
  border: 1px solid var(--border-color);
  margin-bottom: 0.75rem;
}

.xp-progress-bar-fill {
  height: 100%;
  background: linear-gradient(90deg, var(--color-primary), var(--color-secondary));
  border-radius: var(--radius-full);
  transition: width 0.5s ease-out;
}

.xp-hint {
  font-size: 0.78rem;
  color: var(--text-muted);
  font-style: italic;
}

.badges-grid {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 1rem;
  margin-top: 1rem;
}

.badge-card {
  background-color: var(--bg-input);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-md);
  padding: 1rem;
  display: flex;
  gap: 1rem;
  align-items: center;
  transition: var(--transition-fast);
}

.badge-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 4px 6px rgba(0,0,0,0.05);
}

.badge-card.locked {
  opacity: 0.5;
  background-color: rgba(0, 0, 0, 0.05);
}

.badge-icon-wrapper {
  background-color: var(--bg-card);
  color: var(--color-warn);
  width: 48px;
  height: 48px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  box-shadow: var(--shadow-main);
  flex-shrink: 0;
  border: 1px solid var(--border-color);
}

.badge-card.locked .badge-icon-wrapper {
  color: var(--text-muted);
  background-color: var(--bg-input);
}

.badge-icon {
  font-size: 24px !important;
}

.badge-name {
  font-weight: 700;
  font-size: 0.95rem;
  margin-bottom: 2px;
}

.badge-desc {
  font-size: 0.78rem;
  color: var(--text-muted);
  margin-bottom: 6px;
  line-height: 1.3;
}

.badge-status-tag {
  font-size: 0.7rem;
  font-weight: 700;
  padding: 0.1rem 0.4rem;
  border-radius: var(--radius-sm);
}

.tag-unlocked {
  background-color: rgba(16, 185, 129, 0.1);
  color: var(--color-success);
}

.tag-locked {
  background-color: rgba(156, 163, 175, 0.1);
  color: var(--text-muted);
}

.btn-flex {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.border-bottom {
  border-bottom: 1px solid var(--border-color);
}

.border-top {
  border-top: 1px solid var(--border-color);
}

.pb-5 { padding-bottom: 1.25rem; }
.pt-5 { padding-top: 1.25rem; }
.mb-5 { margin-bottom: 1.25rem; }
.mb-6 { margin-bottom: 1.5rem; }
.mt-6 { margin-top: 1.5rem; }
.mt-3 { margin-top: 0.75rem; }
.mt-4 { margin-top: 1rem; }

.loading-inline, .no-history-inline {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  color: var(--text-muted);
  font-size: 0.9rem;
  padding: 2rem 0;
  text-align: center;
}

.user-comments-list {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  margin-top: 1rem;
}

.user-comment-row {
  background-color: var(--bg-input);
  border: 1px solid var(--border-color);
  padding: 1rem;
  border-radius: var(--radius-md);
  cursor: pointer;
  transition: var(--transition-fast);
}

.user-comment-row:hover {
  border-color: var(--color-primary);
  transform: translateX(4px);
}

.user-comment-header {
  display: flex;
  justify-content: space-between;
  margin-bottom: 0.4rem;
  font-size: 0.8rem;
}

.user-comment-manga {
  font-weight: 700;
  color: var(--color-secondary);
}

.user-comment-date {
  color: var(--text-muted);
}

.user-comment-content {
  font-size: 0.9rem;
  line-height: 1.4;
  margin-bottom: 0.25rem;
  word-break: break-word;
}

.click-to-view {
  font-size: 0.72rem;
  color: var(--text-muted);
  font-style: italic;
  display: block;
  text-align: right;
}

.spinner-sm {
  width: 20px;
  height: 20px;
  border-width: 2px;
}

@media (max-width: 768px) {
  .profile-layout {
    grid-template-columns: 1fr;
    gap: 1.5rem;
  }
  .avatar-presets-grid {
    grid-template-columns: repeat(4, 1fr);
  }
  .badges-grid {
    grid-template-columns: 1fr;
  }
  .profile-content-card {
    padding: 1.25rem;
  }
}
</style>
