import { Routes } from '@angular/router';
import { TasksStore } from './data-access/tasks.store';

/** TR-F06: TasksStore lives as long as the user stays under /tasks. */
export const tasksRoutes: Routes = [
  {
    path: '',
    providers: [TasksStore],
    children: [
      {
        path: '',
        title: 'My tasks · Tasked',
        loadComponent: () => import('./pages/task-list.page').then((m) => m.TaskListPage),
      },
      {
        path: 'new',
        title: 'New task · Tasked',
        loadComponent: () => import('./pages/task-new.page').then((m) => m.TaskNewPage),
      },
      {
        path: ':taskId/edit',
        title: 'Edit task · Tasked',
        loadComponent: () => import('./pages/task-edit.page').then((m) => m.TaskEditPage),
      },
    ],
  },
];
