# Examples

Complete examples for integrating Scanner Bridge into your web application.

## Table of Contents

- [Basic JavaScript](#basic-javascript)
- [React Hook](#react-hook)
- [Vue.js Composition API](#vuejs-composition-api)
- [Angular Service](#angular-service)
- [TypeScript Example](#typescript-example)
- [Error Handling](#error-handling)
- [Advanced Usage](#advanced-usage)

---

## Basic JavaScript

### Simple Connection and Scan

```javascript
class ScannerBridge {
  constructor(url = 'ws://127.0.0.1:8765/', token = 'scanner-bridge-token-2024') {
    this.url = url;
    this.token = token;
    this.ws = null;
    this.devices = [];
    this.onDevicesUpdate = null;
    this.onImageReceived = null;
    this.onError = null;
  }

  connect() {
    return new Promise((resolve, reject) => {
      if (this.ws?.readyState === WebSocket.OPEN) {
        resolve();
        return;
      }

      this.ws = new WebSocket(this.url);

      this.ws.onopen = () => {
        console.log('Connected to Scanner Bridge');
        this.listDevices();
        resolve();
      };

      this.ws.onmessage = (event) => {
        if (event.data instanceof Blob) {
          // Binary image data
          this.handleImageData(event.data);
        } else {
          // JSON response
          this.handleJsonResponse(JSON.parse(event.data));
        }
      };

      this.ws.onerror = (error) => {
        console.error('WebSocket error:', error);
        if (this.onError) this.onError(error);
        reject(error);
      };

      this.ws.onclose = () => {
        console.log('Disconnected from Scanner Bridge');
      };
    });
  }

  listDevices() {
    if (!this.ws || this.ws.readyState !== WebSocket.OPEN) {
      throw new Error('Not connected');
    }

    this.ws.send(JSON.stringify({
      command: 'LIST_DEVICES',
      token: this.token
    }));
  }

  scan(deviceId, options = {}) {
    return new Promise((resolve, reject) => {
      if (!this.ws || this.ws.readyState !== WebSocket.OPEN) {
        reject(new Error('Not connected'));
        return;
      }

      if (!deviceId) {
        reject(new Error('Device ID required'));
        return;
      }

      // Setup image receiver
      this.imageResolve = resolve;
      this.imageReject = reject;
      this.imageBuffer = [];
      this.expectedSize = 0;

      // Send scan command
      this.ws.send(JSON.stringify({
        command: 'SCAN',
        deviceId: deviceId,
        protocol: options.protocol || 'WIA',
        dpi: options.dpi || 300,
        colorMode: options.colorMode || 'color',
        outputFormat: options.outputFormat || 'PNG',
        scanSource: options.scanSource || 'Glass',
        token: this.token
      }));
    });
  }

  handleJsonResponse(response) {
    if (response.success && response.data && Array.isArray(response.data)) {
      // Device list
      this.devices = response.data;
      if (this.onDevicesUpdate) {
        this.onDevicesUpdate(this.devices);
      }
    } else if (response.success && response.imageSize !== undefined) {
      // Scan started, expect binary data
      this.expectedSize = response.imageSize;
      this.imageBuffer = [];
    } else if (!response.success) {
      // Error
      if (this.imageReject) {
        this.imageReject(new Error(response.error || response.message));
        this.imageReject = null;
      }
      if (this.onError) {
        this.onError(new Error(response.error || response.message));
      }
    }
  }

  handleImageData(blob) {
    const reader = new FileReader();
    reader.onload = (e) => {
      const arrayBuffer = e.target.result;
      this.imageBuffer.push(new Uint8Array(arrayBuffer));

      const totalReceived = this.imageBuffer.reduce(
        (sum, chunk) => sum + chunk.length,
        0
      );

      // Check if we have all data
      if (blob.size < 8192 || (this.expectedSize > 0 && totalReceived >= this.expectedSize)) {
        // Combine all chunks
        const totalLength = this.imageBuffer.reduce(
          (sum, chunk) => sum + chunk.length,
          0
        );
        const combined = new Uint8Array(totalLength);
        let offset = 0;
        for (const chunk of this.imageBuffer) {
          combined.set(chunk, offset);
          offset += chunk.length;
        }

        // Create blob and resolve
        const imageBlob = new Blob([combined], { type: 'image/png' });
        if (this.imageResolve) {
          this.imageResolve(imageBlob);
          this.imageResolve = null;
        }
        if (this.onImageReceived) {
          this.onImageReceived(imageBlob);
        }

        // Reset
        this.imageBuffer = [];
        this.expectedSize = 0;
      }
    };
    reader.readAsArrayBuffer(blob);
  }

  disconnect() {
    if (this.ws) {
      this.ws.close();
      this.ws = null;
    }
  }
}

// Usage
const scanner = new ScannerBridge();

// Connect
await scanner.connect();

// Listen for device updates
scanner.onDevicesUpdate = (devices) => {
  console.log('Available devices:', devices);
  
  // Auto-scan from first device
  if (devices.length > 0) {
    scanner.scan(devices[0].id, {
      dpi: 300,
      colorMode: 'color',
      scanSource: 'Glass'
    }).then((imageBlob) => {
      const imageUrl = URL.createObjectURL(imageBlob);
      const img = document.createElement('img');
      img.src = imageUrl;
      document.body.appendChild(img);
    }).catch((error) => {
      console.error('Scan error:', error);
    });
  }
};

// Listen for errors
scanner.onError = (error) => {
  alert('Scanner error: ' + error.message);
};
```

---

## React Hook

See the complete React hook implementation in [`src/hooks/useScannerBridge.js`](../crime/crime-frontend/src/hooks/useScannerBridge.js).

### Basic Usage

```jsx
import { useScannerBridge } from './hooks/useScannerBridge';

function ScannerComponent() {
  const {
    isConnected,
    devices,
    selectedDeviceId,
    selectDevice,
    isScanning,
    scan
  } = useScannerBridge();

  const handleScan = async () => {
    if (!selectedDeviceId) {
      alert('Please select a device');
      return;
    }

    try {
      const imageBlob = await scan({
        dpi: 300,
        colorMode: 'color',
        scanSource: 'Glass'
      });

      // Use the image
      const imageUrl = URL.createObjectURL(imageBlob);
      setScannedImage(imageUrl);
    } catch (error) {
      console.error('Scan failed:', error);
      alert('Scan failed: ' + error.message);
    }
  };

  return (
    <div>
      {!isConnected && <p>Connecting to Scanner Bridge...</p>}
      
      {devices.length === 0 && isConnected && (
        <p>No scanners found</p>
      )}

      {devices.length > 0 && (
        <select
          value={selectedDeviceId || ''}
          onChange={(e) => selectDevice(e.target.value)}
        >
          {devices.map(device => (
            <option key={device.id} value={device.id}>
              {device.name} ({device.protocol})
            </option>
          ))}
        </select>
      )}

      <button
        onClick={handleScan}
        disabled={!isConnected || !selectedDeviceId || isScanning}
      >
        {isScanning ? 'Scanning...' : 'Scan'}
      </button>
    </div>
  );
}
```

---

## Vue.js Composition API

```vue
<template>
  <div>
    <div v-if="!isConnected">Connecting...</div>
    
    <select v-model="selectedDeviceId" v-if="devices.length > 0">
      <option value="">Select device</option>
      <option
        v-for="device in devices"
        :key="device.id"
        :value="device.id"
      >
        {{ device.name }} ({{ device.protocol }})
      </option>
    </select>

    <button
      @click="handleScan"
      :disabled="!isConnected || !selectedDeviceId || isScanning"
    >
      {{ isScanning ? 'Scanning...' : 'Scan' }}
    </button>

    <img v-if="scannedImage" :src="scannedImage" alt="Scanned" />
  </div>
</template>

<script setup>
import { ref, onMounted, onUnmounted } from 'vue';
import scannerBridgeConnection from './scannerBridgeConnection';

const isConnected = ref(false);
const devices = ref([]);
const selectedDeviceId = ref(null);
const isScanning = ref(false);
const scannedImage = ref(null);

const handleStateChange = (state) => {
  isConnected.value = state.isConnected;
  devices.value = state.devices;
  selectedDeviceId.value = state.selectedDeviceId;
  isScanning.value = state.isScanning;
};

onMounted(() => {
  scannerBridgeConnection.addListener(handleStateChange);
  if (!scannerBridgeConnection.isConnected) {
    scannerBridgeConnection.connect();
  }
});

onUnmounted(() => {
  scannerBridgeConnection.removeListener(handleStateChange);
});

const handleScan = async () => {
  try {
    const imageBlob = await scannerBridgeConnection.scan({
      dpi: 300,
      colorMode: 'color',
      scanSource: 'Glass'
    });
    scannedImage.value = URL.createObjectURL(imageBlob);
  } catch (error) {
    alert('Scan failed: ' + error.message);
  }
};
</script>
```

---

## Angular Service

```typescript
import { Injectable, Observable, Subject } from '@angular/core';

@Injectable({
  providedIn: 'root'
})
export class ScannerBridgeService {
  private ws: WebSocket | null = null;
  private readonly url = 'ws://127.0.0.1:8765/';
  private readonly token = 'scanner-bridge-token-2024';
  
  private devicesSubject = new Subject<Device[]>();
  private connectionSubject = new Subject<boolean>();
  private imageSubject = new Subject<Blob>();

  devices$ = this.devicesSubject.asObservable();
  connected$ = this.connectionSubject.asObservable();
  image$ = this.imageSubject.asObservable();

  private imageBuffer: Uint8Array[] = [];
  private expectedSize = 0;
  private imageResolve?: (blob: Blob) => void;
  private imageReject?: (error: Error) => void;

  connect(): Promise<void> {
    return new Promise((resolve, reject) => {
      if (this.ws?.readyState === WebSocket.OPEN) {
        resolve();
        return;
      }

      this.ws = new WebSocket(this.url);

      this.ws.onopen = () => {
        this.connectionSubject.next(true);
        this.listDevices();
        resolve();
      };

      this.ws.onmessage = (event) => {
        if (event.data instanceof Blob) {
          this.handleImageData(event.data);
        } else {
          this.handleJsonResponse(JSON.parse(event.data));
        }
      };

      this.ws.onerror = (error) => {
        this.connectionSubject.next(false);
        reject(error);
      };

      this.ws.onclose = () => {
        this.connectionSubject.next(false);
      };
    });
  }

  listDevices(): void {
    if (!this.ws || this.ws.readyState !== WebSocket.OPEN) {
      throw new Error('Not connected');
    }

    this.ws.send(JSON.stringify({
      command: 'LIST_DEVICES',
      token: this.token
    }));
  }

  scan(deviceId: string, options: ScanOptions = {}): Promise<Blob> {
    return new Promise((resolve, reject) => {
      if (!this.ws || this.ws.readyState !== WebSocket.OPEN) {
        reject(new Error('Not connected'));
        return;
      }

      this.imageResolve = resolve;
      this.imageReject = reject;
      this.imageBuffer = [];
      this.expectedSize = 0;

      this.ws.send(JSON.stringify({
        command: 'SCAN',
        deviceId,
        protocol: options.protocol || 'WIA',
        dpi: options.dpi || 300,
        colorMode: options.colorMode || 'color',
        outputFormat: options.outputFormat || 'PNG',
        scanSource: options.scanSource || 'Glass',
        token: this.token
      }));
    });
  }

  private handleJsonResponse(response: any): void {
    if (response.success && response.data && Array.isArray(response.data)) {
      this.devicesSubject.next(response.data);
    } else if (response.success && response.imageSize !== undefined) {
      this.expectedSize = response.imageSize;
      this.imageBuffer = [];
    } else if (!response.success) {
      if (this.imageReject) {
        this.imageReject(new Error(response.error || response.message));
        this.imageReject = undefined;
      }
    }
  }

  private handleImageData(blob: Blob): void {
    const reader = new FileReader();
    reader.onload = (e) => {
      const arrayBuffer = e.target.result as ArrayBuffer;
      this.imageBuffer.push(new Uint8Array(arrayBuffer));

      const totalReceived = this.imageBuffer.reduce(
        (sum, chunk) => sum + chunk.length,
        0
      );

      if (blob.size < 8192 || (this.expectedSize > 0 && totalReceived >= this.expectedSize)) {
        const totalLength = this.imageBuffer.reduce(
          (sum, chunk) => sum + chunk.length,
          0
        );
        const combined = new Uint8Array(totalLength);
        let offset = 0;
        for (const chunk of this.imageBuffer) {
          combined.set(chunk, offset);
          offset += chunk.length;
        }

        const imageBlob = new Blob([combined], { type: 'image/png' });
        if (this.imageResolve) {
          this.imageResolve(imageBlob);
          this.imageResolve = undefined;
        }
        this.imageSubject.next(imageBlob);

        this.imageBuffer = [];
        this.expectedSize = 0;
      }
    };
    reader.readAsArrayBuffer(blob);
  }

  disconnect(): void {
    if (this.ws) {
      this.ws.close();
      this.ws = null;
    }
  }
}

interface Device {
  id: string;
  name: string;
  protocol: string;
  capabilities: {
    supportsColor: boolean;
    supportsGrayscale: boolean;
    supportsBW: boolean;
    minDpi: number;
    maxDpi: number;
    supportedFormats: string[];
  };
}

interface ScanOptions {
  dpi?: number;
  colorMode?: 'color' | 'grayscale' | 'bw';
  outputFormat?: 'PNG' | 'JPG';
  scanSource?: 'Glass' | 'Feeder';
  protocol?: string;
}
```

### Angular Component Usage

```typescript
import { Component, OnInit, OnDestroy } from '@angular/core';
import { ScannerBridgeService } from './scanner-bridge.service';
import { Subscription } from 'rxjs';

@Component({
  selector: 'app-scanner',
  template: `
    <div>
      <select [(ngModel)]="selectedDeviceId">
        <option *ngFor="let device of devices" [value]="device.id">
          {{ device.name }}
        </option>
      </select>
      <button (click)="scan()" [disabled]="isScanning">Scan</button>
      <img *ngIf="imageUrl" [src]="imageUrl" />
    </div>
  `
})
export class ScannerComponent implements OnInit, OnDestroy {
  devices: any[] = [];
  selectedDeviceId: string | null = null;
  isScanning = false;
  imageUrl: string | null = null;
  private subscriptions = new Subscription();

  constructor(private scannerService: ScannerBridgeService) {}

  async ngOnInit() {
    await this.scannerService.connect();

    this.subscriptions.add(
      this.scannerService.devices$.subscribe(devices => {
        this.devices = devices;
        if (devices.length > 0) {
          this.selectedDeviceId = devices[0].id;
        }
      })
    );

    this.subscriptions.add(
      this.scannerService.image$.subscribe(blob => {
        this.imageUrl = URL.createObjectURL(blob);
      })
    );
  }

  async scan() {
    if (!this.selectedDeviceId) return;

    try {
      this.isScanning = true;
      await this.scannerService.scan(this.selectedDeviceId, {
        dpi: 300,
        colorMode: 'color'
      });
    } catch (error) {
      console.error('Scan error:', error);
    } finally {
      this.isScanning = false;
    }
  }

  ngOnDestroy() {
    this.subscriptions.unsubscribe();
  }
}
```

---

## TypeScript Example

```typescript
// scanner-bridge-client.ts

interface Device {
  id: string;
  name: string;
  protocol: 'WIA' | 'TWAIN';
  capabilities: {
    supportsColor: boolean;
    supportsGrayscale: boolean;
    supportsBW: boolean;
    minDpi: number;
    maxDpi: number;
    supportedFormats: string[];
  };
}

interface ScanResponse {
  success: boolean;
  message?: string;
  error?: string;
  imageSize?: number;
  format?: string;
  data?: Device[];
}

interface ScanOptions {
  dpi?: number;
  colorMode?: 'color' | 'grayscale' | 'bw';
  outputFormat?: 'PNG' | 'JPG';
  scanSource?: 'Glass' | 'Feeder';
}

class ScannerBridgeClient {
  private ws: WebSocket | null = null;
  private readonly url: string;
  private readonly token: string;
  private devices: Device[] = [];
  private imageBuffer: Uint8Array[] = [];
  private expectedSize = 0;
  private scanResolve?: (blob: Blob) => void;
  private scanReject?: (error: Error) => void;

  constructor(url = 'ws://127.0.0.1:8765/', token = 'scanner-bridge-token-2024') {
    this.url = url;
    this.token = token;
  }

  async connect(): Promise<void> {
    if (this.ws?.readyState === WebSocket.OPEN) {
      return;
    }

    return new Promise((resolve, reject) => {
      this.ws = new WebSocket(this.url);

      this.ws.onopen = () => {
        resolve();
        this.listDevices();
      };

      this.ws.onmessage = (event) => {
        if (event.data instanceof Blob) {
          this.handleBinaryData(event.data);
        } else {
          this.handleJsonResponse(JSON.parse(event.data) as ScanResponse);
        }
      };

      this.ws.onerror = reject;
      this.ws.onclose = () => {
        this.ws = null;
      };
    });
  }

  async listDevices(): Promise<Device[]> {
    if (!this.ws || this.ws.readyState !== WebSocket.OPEN) {
      throw new Error('Not connected');
    }

    return new Promise((resolve, reject) => {
      const timeout = setTimeout(() => {
        reject(new Error('Timeout waiting for devices'));
      }, 10000);

      const originalHandler = this.ws!.onmessage;
      this.ws!.onmessage = (event) => {
        if (!(event.data instanceof Blob)) {
          const response = JSON.parse(event.data) as ScanResponse;
          if (response.success && response.data) {
            clearTimeout(timeout);
            this.devices = response.data;
            this.ws!.onmessage = originalHandler;
            resolve(this.devices);
          }
        }
      };

      this.send({
        command: 'LIST_DEVICES',
        token: this.token
      });
    });
  }

  async scan(deviceId: string, options: ScanOptions = {}): Promise<Blob> {
    if (!this.ws || this.ws.readyState !== WebSocket.OPEN) {
      throw new Error('Not connected');
    }

    if (!deviceId) {
      throw new Error('Device ID required');
    }

    return new Promise((resolve, reject) => {
      this.scanResolve = resolve;
      this.scanReject = reject;
      this.imageBuffer = [];
      this.expectedSize = 0;

      const device = this.devices.find(d => d.id === deviceId);
      const protocol = device?.protocol || 'WIA';

      this.send({
        command: 'SCAN',
        deviceId,
        protocol,
        dpi: options.dpi ?? 300,
        colorMode: options.colorMode ?? 'color',
        outputFormat: options.outputFormat ?? 'PNG',
        scanSource: options.scanSource ?? 'Glass',
        token: this.token
      });
    });
  }

  private handleJsonResponse(response: ScanResponse): void {
    if (response.success && response.data && Array.isArray(response.data)) {
      this.devices = response.data;
    } else if (response.success && response.imageSize !== undefined) {
      this.expectedSize = response.imageSize;
      this.imageBuffer = [];
    } else if (!response.success) {
      if (this.scanReject) {
        this.scanReject(new Error(response.error || response.message || 'Unknown error'));
        this.scanReject = undefined;
      }
    }
  }

  private handleBinaryData(blob: Blob): void {
    const reader = new FileReader();
    reader.onload = (e) => {
      const arrayBuffer = e.target.result as ArrayBuffer;
      this.imageBuffer.push(new Uint8Array(arrayBuffer));

      const totalReceived = this.imageBuffer.reduce(
        (sum, chunk) => sum + chunk.length,
        0
      );

      if (blob.size < 8192 || (this.expectedSize > 0 && totalReceived >= this.expectedSize)) {
        const totalLength = this.imageBuffer.reduce(
          (sum, chunk) => sum + chunk.length,
          0
        );
        const combined = new Uint8Array(totalLength);
        let offset = 0;
        for (const chunk of this.imageBuffer) {
          combined.set(chunk, offset);
          offset += chunk.length;
        }

        const imageBlob = new Blob([combined], { type: 'image/png' });
        if (this.scanResolve) {
          this.scanResolve(imageBlob);
          this.scanResolve = undefined;
        }

        this.imageBuffer = [];
        this.expectedSize = 0;
      }
    };
    reader.readAsArrayBuffer(blob);
  }

  private send(data: any): void {
    if (this.ws && this.ws.readyState === WebSocket.OPEN) {
      this.ws.send(JSON.stringify(data));
    } else {
      throw new Error('WebSocket is not connected');
    }
  }

  disconnect(): void {
    if (this.ws) {
      this.ws.close();
      this.ws = null;
    }
  }

  getDevices(): Device[] {
    return this.devices;
  }

  isConnected(): boolean {
    return this.ws?.readyState === WebSocket.OPEN;
  }
}

// Usage
async function example() {
  const client = new ScannerBridgeClient();
  
  try {
    await client.connect();
    console.log('Connected!');

    const devices = await client.listDevices();
    console.log('Available devices:', devices);

    if (devices.length > 0) {
      const imageBlob = await client.scan(devices[0].id, {
        dpi: 300,
        colorMode: 'color',
        scanSource: 'Glass'
      });

      const imageUrl = URL.createObjectURL(imageBlob);
      console.log('Scanned image URL:', imageUrl);
    }
  } catch (error) {
    console.error('Error:', error);
  } finally {
    client.disconnect();
  }
}
```

---

## Error Handling

### Comprehensive Error Handling

```javascript
class ScannerBridge {
  // ... existing code ...

  async scan(deviceId, options = {}) {
    return new Promise((resolve, reject) => {
      // Setup timeout
      const timeout = setTimeout(() => {
        reject(new Error('Scan operation timed out'));
        this.scanResolve = undefined;
        this.scanReject = undefined;
      }, 120000); // 2 minutes

      // Wrap resolve/reject to clear timeout
      const originalResolve = resolve;
      const originalReject = reject;

      this.scanResolve = (blob) => {
        clearTimeout(timeout);
        originalResolve(blob);
      };

      this.scanReject = (error) => {
        clearTimeout(timeout);
        originalReject(error);
      };

      // ... send scan command ...
    });
  }

  handleJsonResponse(response) {
    try {
      if (!response.success) {
        // Handle specific error types
        if (response.error.includes('Authentication')) {
          this.handleAuthError();
        } else if (response.error.includes('Device not found')) {
          this.handleDeviceError();
        } else if (response.error.includes('Feeder')) {
          this.handleFeederError();
        } else {
          this.handleGenericError(response.error);
        }

        if (this.scanReject) {
          this.scanReject(new Error(response.error));
        }
        return;
      }

      // ... handle success ...
    } catch (error) {
      console.error('Error handling response:', error);
      if (this.scanReject) {
        this.scanReject(error);
      }
    }
  }

  handleAuthError() {
    console.error('Authentication failed. Check token.');
    // Reconnect with new token
  }

  handleDeviceError() {
    console.error('Device not found. Refresh device list.');
    this.listDevices();
  }

  handleFeederError() {
    console.warn('Feeder not available. Try Glass source.');
  }

  handleGenericError(message) {
    console.error('Scanner error:', message);
  }
}
```

---

## Advanced Usage

### Multiple Page Scanning

```javascript
async function scanMultiplePages(deviceId, pageCount) {
  const pages = [];
  
  for (let i = 0; i < pageCount; i++) {
    console.log(`Scanning page ${i + 1}...`);
    
    const imageBlob = await scanner.scan(deviceId, {
      dpi: 300,
      scanSource: i === 0 ? 'Feeder' : 'Feeder' // Assume ADF for multi-page
    });
    
    pages.push(imageBlob);
    
    // Wait a moment between scans
    await new Promise(resolve => setTimeout(resolve, 500));
  }
  
  return pages;
}
```

### Image Processing

```javascript
async function scanAndProcess(deviceId) {
  // Scan
  const imageBlob = await scanner.scan(deviceId, {
    dpi: 300,
    colorMode: 'color'
  });

  // Convert to base64 for API upload
  const base64 = await new Promise((resolve) => {
    const reader = new FileReader();
    reader.onloadend = () => resolve(reader.result);
    reader.readAsDataURL(imageBlob);
  });

  // Upload to server
  await fetch('/api/upload', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ image: base64 })
  });

  return imageBlob;
}
```

### Retry Logic

```javascript
async function scanWithRetry(deviceId, options, maxRetries = 3) {
  for (let attempt = 1; attempt <= maxRetries; attempt++) {
    try {
      return await scanner.scan(deviceId, options);
    } catch (error) {
      if (attempt === maxRetries) {
        throw error;
      }
      
      console.warn(`Scan attempt ${attempt} failed, retrying...`);
      await new Promise(resolve => setTimeout(resolve, 1000 * attempt));
    }
  }
}
```

---

For more examples, see the `example-client.html` file included with the application.
