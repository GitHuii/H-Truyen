import { defineStore } from 'pinia';
import { HubConnectionBuilder } from '@microsoft/signalr';
import { request, HUB_BASE_URL } from '../services/api';

export const useNotificationsStore = defineStore('notifications', {
  state: () => ({
    notifications: [],
    unreadCount: 0,
    connection: null,
    toasts: [], // List of active popup toasts
  }),

  actions: {
    async fetchNotifications() {
      try {
        const data = await request('/notification');
        this.notifications = data;
        this.unreadCount = data.filter(n => !n.isRead).length;
        return data;
      } catch (err) {
        console.error('Failed to fetch notifications:', err);
      }
    },

    async markAsRead(id) {
      try {
        await request(`/notification/${id}/read`, { method: 'POST' });
        const idx = this.notifications.findIndex(n => n.id === id);
        if (idx !== -1 && !this.notifications[idx].isRead) {
          this.notifications[idx].isRead = true;
          this.unreadCount = Math.max(0, this.unreadCount - 1);
        }
      } catch (err) {
        console.error('Failed to mark notification as read:', err);
      }
    },

    addToast(title, content, type = 'info') {
      const id = Date.now() + Math.random().toString();
      this.toasts.push({ id, title, content, type });
      
      // Auto dismiss toast after 5 seconds
      setTimeout(() => {
        this.removeToast(id);
      }, 5000);
    },

    removeToast(id) {
      this.toasts = this.toasts.filter(t => t.id !== id);
    },

    // Connect to SignalR Hub
    connectSignalR(token) {
      if (this.connection) return;

      this.connection = new HubConnectionBuilder()
        .withUrl(`${HUB_BASE_URL}/notificationHub`, {
          accessTokenFactory: () => token
        })
        .withAutomaticReconnect()
        .build();

      this.connection.on('ReceiveNotification', (notification) => {
        // Add to notification list
        this.notifications.unshift({
          id: notification.id,
          title: notification.title,
          content: notification.content,
          isRead: false,
          createdAt: notification.createdAt
        });
        this.unreadCount++;

        // Add visual toast popup
        this.addToast(notification.title, notification.content, 'info');
      });

      this.connection.start()
        .then(() => console.log('SignalR connection established!'))
        .catch(err => console.error('SignalR Connection Error: ', err));
    },

    disconnectSignalR() {
      if (this.connection) {
        this.connection.stop();
        this.connection = null;
        console.log('SignalR disconnected!');
      }
    }
  }
});
